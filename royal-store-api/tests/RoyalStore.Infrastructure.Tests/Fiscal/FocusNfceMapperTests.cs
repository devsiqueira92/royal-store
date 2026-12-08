using RoyalStore.Domain.Billing;
using RoyalStore.Domain.Catalog;
using RoyalStore.Domain.Fiscal;
using RoyalStore.Domain.Payments;
using RoyalStore.Domain.Sales;
using RoyalStore.Infrastructure.Fiscal.Focus;

namespace RoyalStore.Infrastructure.Tests.Fiscal;

/// <summary>The NFC-e payload sent to Focus NFe, built from what the sale froze at checkout.</summary>
public sealed class FocusNfceMapperTests
{
    private static readonly Guid Tenant = Guid.NewGuid();
    private const string Cnpj = "11222333000181";

    private static FiscalIssuer Issuer(TaxRegime regime = TaxRegime.Mei) =>
        FiscalIssuer.Create(Tenant, "Loja Ltda", null, Cnpj, "123456789",
            BillingAddress.Create("01001000", "Rua A", "1", null, "Centro", "São Paulo", "SP").Value,
            regime, FiscalEnvironment.Homologation, 1).Value;

    private static SaleItemFiscalSnapshot Fiscal(string? ncm = "61091000", string? icms = "102", string? cfop = "5102",
        string? classTrib = null, string? pisCofins = "49") =>
        new("0", ncm, null, cfop, icms, pisCofins, classTrib is null ? null : classTrib[..3], null, null, false, classTrib);

    private sealed record Line(decimal Quantity, decimal UnitPrice, SaleItemFiscalSnapshot? Fiscal = null, string Unit = "UN");

    /// <summary>A sale whose header carries <paramref name="discount"/> and <paramref name="surcharge"/>, paid in full
    /// by <paramref name="payments"/>.</summary>
    private static Sale NewSale(Line[] lines, (FiscalPaymentType Type, decimal Amount, string? Flag)[] payments,
        decimal discount = 0m, decimal surcharge = 0m, FulfillmentMode mode = FulfillmentMode.Pickup)
    {
        var subtotal = lines.Sum(l => l.Quantity * l.UnitPrice);
        var total = subtotal - discount + surcharge;
        var sale = Sale.Create(Guid.NewGuid(), Tenant, null, "user", null, subtotal, discount, 0, 0, 0, total, 0, 0,
            mode, mode == FulfillmentMode.Pickup ? "main" : null, SaleAddress.Empty, null, DateTime.UtcNow, DateTime.UtcNow,
            surcharge).Value;

        foreach (var line in lines)
        {
            var item = SaleItem.Create(Guid.NewGuid(), Tenant, sale.Id, Guid.NewGuid(), Guid.NewGuid(), ItemType.Product,
                "Camiseta", "789", line.Quantity, line.UnitPrice, 0m, 0m,
                new SaleItemCatalogSnapshot("M / Azul", "M", "Azul", "CAM-M-AZ", null, line.Unit),
                line.Fiscal ?? Fiscal(), SaleItemTaxRates.None).Value;
            Assert.True(sale.AddItem(item).IsSuccess);
        }

        foreach (var (type, amount, flag) in payments)
        {
            var payment = SalePayment.Create(Guid.NewGuid(), Tenant, sale.Id, type, amount, Guid.NewGuid(),
                new PaymentCardDetails(flag, null, 1)).Value;
            Assert.True(sale.AddPayment(payment).IsSuccess);
        }

        return sale;
    }

    [Fact]
    public void Mei_sends_the_csosn_in_icms_situacao_tributaria_with_the_inherited_ncm()
    {
        var sale = NewSale([new Line(2, 50m)], [(FiscalPaymentType.Cash, 100m, null)]);

        var request = FocusNfceMapper.Map(sale, Issuer(), sendIbsCbsForSimples: false).Value;

        var item = Assert.Single(request.Items);
        Assert.Equal("102", item.IcmsSituacaoTributaria);
        Assert.Equal("61091000", item.CodigoNcm);
        Assert.Equal(("UN", 2m, "UN", 2m, 100m), (item.UnidadeComercial, item.QuantidadeComercial,
            item.UnidadeTributavel, item.QuantidadeTributavel, item.ValorBruto));
        Assert.Equal("Camiseta - M / Azul", item.Descricao);
        Assert.Equal("1", request.PresencaComprador);
        Assert.Equal(Cnpj, request.CnpjEmitente);
    }

    [Theory]
    [InlineData(TaxRegime.Mei, "00")]
    [InlineData(TaxRegime.SimplesNacional, "40")]
    [InlineData(TaxRegime.Normal, "102")]
    public void Icms_code_of_the_wrong_table_is_refused(TaxRegime regime, string icms)
    {
        var sale = NewSale([new Line(1, 10m, Fiscal(icms: icms))], [(FiscalPaymentType.Cash, 10m, null)]);

        var result = FocusNfceMapper.Map(sale, Issuer(regime), sendIbsCbsForSimples: false);

        Assert.Equal("fiscal_issuer.icms_situation_mismatch", result.Error.Code);
    }

    [Theory]
    [InlineData(TaxRegime.Mei, "01", "fiscal_issuer.pis_cofins_situation_mismatch")]
    [InlineData(TaxRegime.SimplesNacional, "03", "fiscal_issuer.pis_cofins_situation_mismatch")]
    [InlineData(TaxRegime.Mei, "50", "fiscal_issuer.pis_cofins_situation_invalid")]
    [InlineData(TaxRegime.Mei, null, "fiscal_issuer.pis_cofins_situation_invalid")]
    public void Pis_cofins_cst_must_suit_a_sale_and_the_regime(TaxRegime regime, string? pisCofins, string code)
    {
        var sale = NewSale([new Line(1, 10m, Fiscal(pisCofins: pisCofins))], [(FiscalPaymentType.Cash, 10m, null)]);

        Assert.Equal(code, FocusNfceMapper.Map(sale, Issuer(regime), false).Error.Code);
    }

    [Theory]
    [InlineData(TaxRegime.Mei, "49")]
    [InlineData(TaxRegime.Mei, "04")]
    [InlineData(TaxRegime.Normal, "01")]
    public void Pis_cofins_cst_of_the_regime_is_sent(TaxRegime regime, string pisCofins)
    {
        var icms = regime == TaxRegime.Normal ? "00" : "102";
        var sale = NewSale([new Line(1, 10m, Fiscal(icms: icms, pisCofins: pisCofins))], [(FiscalPaymentType.Cash, 10m, null)]);

        Assert.Equal(pisCofins, Assert.Single(FocusNfceMapper.Map(sale, Issuer(regime), false).Value.Items).PisSituacaoTributaria);
    }

    [Theory]
    [InlineData("102", "01", false)]
    [InlineData("102", "49", true)]
    [InlineData("00", null, false)]
    [InlineData(null, "49", true)]
    public void Tax_profile_is_checked_against_the_mei_regime(string? icms, string? pisCofins, bool valid)
    {
        Assert.Equal(valid, Issuer().ValidateTaxProfile(icms, pisCofins).IsSuccess);
    }

    /// <summary>The profile keeps one CST for both contributions: that only holds while the two tables agree.</summary>
    [Fact]
    public void Pis_and_cofins_tables_have_the_same_codes()
    {
        Assert.Equal(FiscalCodes.PisCsts.Select(c => c.Code), FiscalCodes.CofinsCsts.Select(c => c.Code));
        Assert.Equal(33, FiscalCodes.CofinsCsts.Count);
    }

    [Fact]
    public void Codes_offered_follow_the_regime()
    {
        Assert.Equal("102", FiscalCodes.IcmsCodesOf(TaxRegime.Mei)[1].Code);
        Assert.Equal("00", FiscalCodes.IcmsCodesOf(TaxRegime.Normal)[0].Code);
        Assert.DoesNotContain(FiscalCodes.PisCofinsCodesOf(TaxRegime.Mei), c => c.Code is "01" or "02" or "03");
        Assert.Contains(FiscalCodes.PisCofinsCodesOf(TaxRegime.Normal), c => c.Code == "01");
    }

    [Fact]
    public void Normal_regime_sends_the_cst()
    {
        var sale = NewSale([new Line(1, 10m, Fiscal(icms: "00"))], [(FiscalPaymentType.Cash, 10m, null)]);

        Assert.Equal("00", Assert.Single(FocusNfceMapper.Map(sale, Issuer(TaxRegime.Normal), false).Value.Items).IcmsSituacaoTributaria);
    }

    [Theory]
    [InlineData("6109100")]
    [InlineData("6109.10")]
    public void Ncm_must_have_eight_digits(string ncm)
    {
        var sale = NewSale([new Line(1, 10m, Fiscal(ncm: ncm))], [(FiscalPaymentType.Cash, 10m, null)]);

        Assert.Equal("fiscal.ncm_invalid", FocusNfceMapper.Map(sale, Issuer(), false).Error.Code);
    }

    [Theory]
    [InlineData("6102")]
    [InlineData("5949")]
    [InlineData("01")]
    public void Cfop_outside_the_nfce_table_is_refused(string cfop)
    {
        var sale = NewSale([new Line(1, 10m, Fiscal(cfop: cfop))], [(FiscalPaymentType.Cash, 10m, null)]);

        Assert.Equal("fiscal.cfop_invalid", FocusNfceMapper.Map(sale, Issuer(), false).Error.Code);
    }

    [Fact]
    public void Header_discount_and_surcharge_are_split_to_the_cent()
    {
        var sale = NewSale([new Line(1, 10m), new Line(1, 10m), new Line(1, 10m)],
            [(FiscalPaymentType.PixDynamic, 30m, null)], discount: 10m, surcharge: 10m);

        var items = FocusNfceMapper.Map(sale, Issuer(), false).Value.Items;

        Assert.Equal([3.33m, 3.33m, 3.34m], items.Select(i => i.ValorDesconto!.Value));
        Assert.Equal(10m, items.Sum(i => i.ValorOutrasDespesas!.Value));
        Assert.Equal(sale.TotalAmount,
            items.Sum(i => i.ValorBruto - (i.ValorDesconto ?? 0) + (i.ValorOutrasDespesas ?? 0)));
    }

    [Fact]
    public void Payments_carry_the_fiscal_code_card_group_and_change()
    {
        var sale = NewSale([new Line(1, 100m)],
        [
            (FiscalPaymentType.CreditCard, 50m, "Mastercard"),
            (FiscalPaymentType.PixDynamic, 30m, null),
            (FiscalPaymentType.Cash, 30m, null),
        ]);

        var request = FocusNfceMapper.Map(sale, Issuer(), false).Value;

        Assert.Equal(
        [
            ("03", 50m, "2", "02"),
            ("17", 30m, "2", null),
            ("01", 30m, null, null),
        ], request.FormasPagamento.Select(p => (p.FormaPagamento, p.ValorPagamento, p.TipoIntegracao, p.BandeiraOperadora)));
        Assert.Equal(10m, request.ValorTroco);
    }

    [Fact]
    public void Delivery_is_not_presential()
    {
        var sale = NewSale([new Line(1, 10m)], [(FiscalPaymentType.Cash, 10m, null)], mode: FulfillmentMode.Delivery);

        Assert.Equal("4", FocusNfceMapper.Map(sale, Issuer(), false).Value.PresencaComprador);
    }

    [Theory]
    [InlineData(TaxRegime.Mei, false, false)]
    [InlineData(TaxRegime.Mei, true, true)]
    [InlineData(TaxRegime.Normal, false, true)]
    public void Ibs_cbs_goes_with_the_rule_of_the_operation(TaxRegime regime, bool forSimples, bool sent)
    {
        var icms = regime == TaxRegime.Normal ? "00" : "102";
        var sale = NewSale([new Line(1, 10m, Fiscal(icms: icms, classTrib: "000001"))], [(FiscalPaymentType.Cash, 10m, null)]);

        var item = Assert.Single(FocusNfceMapper.Map(sale, Issuer(regime), forSimples).Value.Items);

        Assert.Equal(sent ? ("000", "000001") : (null, null),
            (item.IbsCbsSituacaoTributaria, item.IbsCbsClassificacaoTributaria));
    }

    [Fact]
    public void Issuer_needs_a_token_of_its_environment_to_issue()
    {
        var issuer = Issuer();
        Assert.False(issuer.CanIssue);

        issuer.LinkProvider("123", "prod", null, null);
        Assert.False(issuer.CanIssue);

        issuer.LinkProvider("123", null, "homolog", null);
        Assert.True(issuer.CanIssue);
        Assert.Equal("prod", issuer.ProductionToken);
    }
}
