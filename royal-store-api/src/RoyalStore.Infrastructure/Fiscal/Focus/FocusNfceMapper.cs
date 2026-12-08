using RoyalStore.Domain.Common;
using RoyalStore.Domain.Fiscal;
using RoyalStore.Domain.Payments;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Infrastructure.Fiscal.Focus;

/// <summary>
/// Builds the Focus NFe NFC-e payload of a sale from what the sale froze at checkout: each item's fiscal snapshot
/// (NCM inherited from the parent product, CFOP/CST resolved from the tax profile, CST/cClassTrib of IBS/CBS from the
/// store's rule) and the payment lines. Never reads the catalog: a later edit must not change an old sale's NFC-e.
/// </summary>
public static class FocusNfceMapper
{
    private const int NcmLength = 8;
    private const int UnitMaxLength = 6;
    private const int ProductCodeMaxLength = 60;
    private const int DescriptionMaxLength = 120;

    private static readonly HashSet<FiscalPaymentType> CardTypes =
        [FiscalPaymentType.CreditCard, FiscalPaymentType.DebitCard];

    /// <summary>Payments SEFAZ asks the card group (tpIntegra) for.</summary>
    private static readonly HashSet<FiscalPaymentType> IntegrationTypes =
        [FiscalPaymentType.CreditCard, FiscalPaymentType.DebitCard, FiscalPaymentType.PixDynamic];

    public static Result<FocusNfceRequest> Map(Sale sale, FiscalIssuer issuer, bool sendIbsCbsForSimples)
    {
        var items = sale.Items.ToList();
        if (items.Count == 0)
            return Error.Validation("fiscal.no_items", "The sale has no items.");

        if (sale.Payments.Count == 0)
            return Error.Validation("fiscal.no_payments", "The sale has no payments.");

        // Sale-level reductions and the surcharge live on the header; the NFC-e only knows them per item.
        // Cashback is not a payment line here: the total already excludes it, so it is a discount too.
        var headerDiscount = sale.DiscountAmount + sale.LoyaltyDiscountApplied + sale.PaymentDiscountApplied
            + sale.CashbackApplied;
        var discounts = Prorate(items, headerDiscount);
        var surcharges = Prorate(items, sale.PaymentSurcharge);
        var sendIbsCbs = issuer.TaxRegime == TaxRegime.Normal || sendIbsCbsForSimples;

        var mapped = new List<FocusNfceItem>(items.Count);
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var fiscal = item.Fiscal;
            var number = i + 1;

            if (fiscal.Ncm is not { Length: NcmLength } ncm || !ncm.All(char.IsAsciiDigit))
                return Error.Validation("fiscal.ncm_invalid", $"Item {number} ({item.ProductName}): the NCM must have 8 digits.");

            // An NFC-e is always a sale to the consumer inside the state, and only accepts a few CFOPs.
            if (!FiscalCodes.IsNfceCfop(fiscal.Cfop))
                return Error.Validation("fiscal.cfop_invalid",
                    $"Item {number} ({item.ProductName}): CFOP '{fiscal.Cfop}' is not accepted on an NFC-e (e.g. 5102).");
            var cfop = fiscal.Cfop!;

            var icms = issuer.ValidateIcmsSituation(fiscal.IcmsCst);
            if (icms.IsFailure)
                return Error.Validation(icms.Error.Code, $"Item {number} ({item.ProductName}): {icms.Error.Message}");

            var pisCofins = issuer.ValidatePisCofinsSituation(fiscal.PisCofinsCst);
            if (pisCofins.IsFailure)
                return Error.Validation(pisCofins.Error.Code, $"Item {number} ({item.ProductName}): {pisCofins.Error.Message}");

            var unit = item.Catalog.UnitMeasure.Trim().ToUpperInvariant();
            if (unit.Length is 0 or > UnitMaxLength)
                return Error.Validation("fiscal.unit_invalid", $"Item {number} ({item.ProductName}): the unit must have up to 6 characters.");

            var gross = Round2(item.Quantity * item.UnitPrice);
            var discount = item.DiscountItem + discounts[i];
            var hasIbsCbs = sendIbsCbs && fiscal.ClassTrib is not null;
            if (hasIbsCbs && !FiscalCodes.IsIbsCbsCst(fiscal.IvaCst))
                return Error.Validation("fiscal.ibs_cbs_cst_invalid",
                    $"Item {number} ({item.ProductName}): the IBS/CBS CST '{fiscal.IvaCst}' must have 3 digits (e.g. 000).");

            mapped.Add(new FocusNfceItem
            {
                NumeroItem = number,
                CodigoProduto = Truncate(item.Catalog.Sku ?? item.ProductCode ?? item.VariantId.ToString("N"), ProductCodeMaxLength),
                Descricao = Truncate(Describe(item), DescriptionMaxLength),
                CodigoNcm = ncm,
                Cest = fiscal.Cest,
                Cfop = cfop,
                UnidadeComercial = unit,
                QuantidadeComercial = item.Quantity,
                ValorUnitarioComercial = item.UnitPrice,
                UnidadeTributavel = unit,
                QuantidadeTributavel = item.Quantity,
                ValorUnitarioTributavel = item.UnitPrice,
                ValorBruto = gross,
                ValorDesconto = discount > 0 ? discount : null,
                ValorOutrasDespesas = surcharges[i] > 0 ? surcharges[i] : null,
                IcmsOrigem = fiscal.Origin,
                IcmsSituacaoTributaria = fiscal.IcmsCst!,
                PisSituacaoTributaria = fiscal.PisCofinsCst,
                CofinsSituacaoTributaria = fiscal.PisCofinsCst,
                IbsCbsSituacaoTributaria = hasIbsCbs ? fiscal.IvaCst : null,
                IbsCbsClassificacaoTributaria = hasIbsCbs ? fiscal.ClassTrib : null,
            });
        }

        var paid = sale.Payments.Sum(p => p.Amount);
        var change = paid - sale.TotalAmount;
        if (change < -Sale.ReconciliationTolerance)
            return Error.Validation("fiscal.payments_short", "The payments do not cover the sale total.");

        return new FocusNfceRequest
        {
            CnpjEmitente = issuer.Cnpj,
            DataEmissao = new DateTimeOffset(DateTime.SpecifyKind(sale.SoldAt, DateTimeKind.Utc)),
            PresencaComprador = sale.FulfillmentMode == FulfillmentMode.Delivery ? "4" : "1",
            ValorTroco = change > Sale.ReconciliationTolerance ? Round2(change) : null,
            Items = mapped,
            FormasPagamento = sale.Payments.Select(MapPayment).ToList(),
        };
    }

    private static FocusNfcePayment MapPayment(SalePayment payment) => new()
    {
        FormaPagamento = ((int)payment.FiscalType).ToString("00"),
        ValorPagamento = payment.Amount,
        TipoIntegracao = IntegrationTypes.Contains(payment.FiscalType) ? "2" : null,
        BandeiraOperadora = CardTypes.Contains(payment.FiscalType) ? FocusCardBrand.From(payment.Card.Flag) : null,
    };

    private static string Describe(SaleItem item)
    {
        var label = item.Catalog.VariantLabel;
        return string.Equals(label, item.ProductName, StringComparison.Ordinal) ? item.ProductName : $"{item.ProductName} - {label}";
    }

    /// <summary>Splits <paramref name="total"/> across the items in proportion to their value, to the cent. The last
    /// item takes the rounding remainder, so the parts always add up to the total.</summary>
    internal static decimal[] Prorate(IReadOnlyList<SaleItem> items, decimal total)
    {
        var parts = new decimal[items.Count];
        total = Round2(total);
        var basis = items.Sum(i => i.TotalPrice);
        if (total <= 0 || basis <= 0)
            return parts;

        var assigned = 0m;
        for (var i = 0; i < items.Count - 1; i++)
        {
            parts[i] = Round2(total * items[i].TotalPrice / basis);
            assigned += parts[i];
        }

        parts[^1] = total - assigned;
        return parts;
    }

    private static decimal Round2(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}

/// <summary>Card brand codes (tBand) from the free text the terminal records.</summary>
internal static class FocusCardBrand
{
    private static readonly Dictionary<string, string> Codes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["visa"] = "01",
        ["mastercard"] = "02",
        ["master"] = "02",
        ["amex"] = "03",
        ["american express"] = "03",
        ["sorocred"] = "04",
        ["diners"] = "05",
        ["elo"] = "06",
        ["hipercard"] = "07",
        ["aura"] = "08",
        ["cabal"] = "09",
    };

    public static string From(string? flag) =>
        flag is not null && Codes.TryGetValue(flag.Trim(), out var code) ? code : "99";
}
