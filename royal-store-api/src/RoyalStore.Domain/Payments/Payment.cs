using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Payments;

/// <summary>
/// One way a tenant can receive payment (e.g., Cash, Pix, Credit Card). Tenant-scoped and never
/// deleted — only activated/deactivated — so a sale that references one always resolves to a valid
/// record, even years later (FR-004, FR-009). Every tenant starts with the defaults and may edit them
/// or add its own; the name is unique per store.
/// </summary>
public sealed class Payment : Entity, IAuditableEntity
{
    public const int NameMaxLength = 100;
    public const int MaxInstallmentsLimit = 24;

    /// <summary>Most installments the seeded credit card accepts; every other default is 1x.</summary>
    private const int DefaultCreditInstallments = 12;

    private readonly List<PaymentFee> _fees = [];

    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = string.Empty;

    /// <summary><see cref="Name"/> as names are compared: ignoring case and surrounding spaces.</summary>
    public string NormalizedName { get; private set; } = string.Empty;

    public PaymentMethodType PaymentMethod { get; private set; }

    /// <summary>Fiscal code of <see cref="PaymentMethod"/> ("03").</summary>
    public string PaymentType { get; private set; } = string.Empty;

    /// <summary>Most installments this method accepts (1 = paid in full only).</summary>
    public int MaxInstallments { get; private set; } = 1;

    /// <summary>Card brands accepted; empty means any. Only card methods have them.</summary>
    public List<CardBrand> AcceptedBrands { get; private set; } = [];

    public IReadOnlyCollection<PaymentFee> Fees => _fees.AsReadOnly();

    /// <summary>The customer pays the fees: the sale's total is raised so that, once they are taken, the
    /// store is left with what it would have charged without them.</summary>
    public bool PassFeesToCustomer { get; private set; }

    /// <summary>D+N of the first installment: days after the sale its money reaches the store.</summary>
    public int SettlementDays { get; private set; }

    /// <summary>Days between installments; 0 receives them all on the first one's day (anticipated).</summary>
    public int SettlementIntervalDays { get; private set; }

    public SettlementTerms Settlement => new(SettlementDays, SettlementIntervalDays);

    /// <summary>
    /// Whether someone other than the customer guarantees the money once the sale is made: the acquirer for
    /// a credit or debit card, the bank for Pix. A bank slip, the store's own credit (crediário) or an
    /// unknown method depend on the customer paying, so what they defer is a pending receivable.
    /// </summary>
    public bool GuaranteesSettlement => GuaranteesSettlementFor(PaymentMethod);

    public static bool GuaranteesSettlementFor(PaymentMethodType type) =>
        type is not (PaymentMethodType.BankSlip or PaymentMethodType.StoreCard or PaymentMethodType.Other);

    public int Discount { get; private set; }
    public bool Active { get; private set; }

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    private Payment() : base(Guid.NewGuid()) { }

    private Payment(Guid tenantId) : base(Guid.NewGuid())
    {
        TenantId = tenantId;
        Active = true;
    }

    public static Result<Payment> Create(
        Guid tenantId,
        string name,
        PaymentMethodType paymentMethod,
        int maxInstallments,
        IReadOnlyCollection<CardBrand>? acceptedBrands = null,
        IReadOnlyCollection<PaymentFeeSpec>? fees = null,
        int discount = 0,
        bool passFeesToCustomer = false,
        SettlementTerms? settlement = null)
    {
        if (tenantId == Guid.Empty)
            return Error.Validation("payment.tenant_required", "Tenant identifier is required.");

        var payment = new Payment(tenantId);
        var update = payment.Update(name, paymentMethod, maxInstallments, acceptedBrands, fees, discount,
            passFeesToCustomer, settlement ?? SettlementTerms.DefaultFor(paymentMethod));
        return update.IsSuccess ? payment : update.Error;
    }

    /// <summary>The form names are compared in.</summary>
    public static string Normalize(string name) => name.Trim().ToUpperInvariant();

    /// <summary>
    /// Replaces everything the user edits. Brands and fees are the complete sets: what is not sent is
    /// removed. Nothing changes when any value is refused. Name uniqueness, and whether past sales
    /// forbid a new type, are checked by the caller. A null <paramref name="settlement"/> keeps the stored one.
    /// </summary>
    public Result Update(
        string name,
        PaymentMethodType paymentMethod,
        int maxInstallments,
        IReadOnlyCollection<CardBrand>? acceptedBrands,
        IReadOnlyCollection<PaymentFeeSpec>? fees,
        int discount,
        bool passFeesToCustomer = false,
        SettlementTerms? settlement = null)
    {
        var terms = settlement ?? Settlement;
        if (!terms.IsValid)
            return Result.Failure(Error.Validation("payment.settlement_days_out_of_range",
                $"Settlement days must be between 0 and {SettlementTerms.MaxDays}."));

        name = name?.Trim() ?? string.Empty;
        if (name.Length == 0)
            return Result.Failure(Error.Validation("payment.name_required", "Payment method name is required."));

        if (name.Length > NameMaxLength)
            return Result.Failure(Error.Validation("payment.name_too_long",
                $"Payment method name must not exceed {NameMaxLength} characters."));

        if (!Enum.IsDefined(paymentMethod))
            return Result.Failure(Error.Validation("payment.method_invalid", "Payment method is invalid."));

        if (maxInstallments is < 1 or > MaxInstallmentsLimit)
            return Result.Failure(Error.Validation("payment.max_installments_out_of_range",
                $"Max installments must be between 1 and {MaxInstallmentsLimit}."));

        var discountCheck = ValidateDiscount(discount);
        if (discountCheck.IsFailure)
            return discountCheck;

        List<CardBrand> brands = [.. (acceptedBrands ?? []).Distinct().Order()];
        if (brands.Any(brand => !Enum.IsDefined(brand)))
            return Result.Failure(Error.Validation("payment.brand_invalid", "Card brand is invalid."));

        if (brands.Count > 0 && !IsCard(paymentMethod))
            return Result.Failure(Error.Validation("payment.brands_only_for_cards",
                "Only card payment methods have accepted brands."));

        var newFees = BuildFees(paymentMethod, maxInstallments, brands, fees ?? []);
        if (newFees.IsFailure)
            return Result.Failure(newFees.Error);

        if (passFeesToCustomer && !CanBePassedOn(newFees.Value, brands, maxInstallments, terms))
            return Result.Failure(Error.Validation("payment.passed_fees_too_high",
                "Fees passed on to the customer must add up to less than 100% of the payment."));

        Name = name;
        NormalizedName = Normalize(name);
        PaymentMethod = paymentMethod;
        PaymentType = ((int)paymentMethod).ToString("D2");
        MaxInstallments = maxInstallments;
        AcceptedBrands = brands;
        Discount = discount;
        PassFeesToCustomer = passFeesToCustomer;
        SettlementDays = terms.FirstDays;
        SettlementIntervalDays = terms.IntervalDays;
        _fees.Clear();
        _fees.AddRange(newFees.Value);

        return Result.Success();
    }

    private Result<List<PaymentFee>> BuildFees(
        PaymentMethodType paymentMethod, int maxInstallments, List<CardBrand> brands,
        IReadOnlyCollection<PaymentFeeSpec> specs)
    {
        var fees = new List<PaymentFee>(specs.Count);

        foreach (var spec in specs)
        {
            var fee = PaymentFee.Create(TenantId, Id, spec);
            if (fee.IsFailure)
                return fee.Error;

            if (spec.Installments is { } count && (count < 1 || count > maxInstallments))
                return Error.Validation("payment.fee_installments_out_of_range",
                    $"Fee installments must be between 1 and the method's maximum ({maxInstallments}).");

            if (spec.Brand is { } brand)
            {
                if (!IsCard(paymentMethod))
                    return Error.Validation("payment.brands_only_for_cards",
                        "Only card payment methods have fees per brand.");

                if (brands.Count > 0 && !brands.Contains(brand))
                    return Error.Validation("payment.fee_brand_not_accepted",
                        $"There is a fee for {brand}, which this payment method does not accept.");
            }

            fees.Add(fee.Value);
        }

        var repeated = fees
            .GroupBy(f => (KindOf(f), f.Brand, f.Installments))
            .Any(g => g.Count() > 1);
        if (repeated)
            return Error.Validation("payment.fee_duplicated",
                "The same fee is informed twice for the same brand and number of installments.");

        return fees;
    }

    /// <summary>Whether the method is charged on a card, and so has a brand.</summary>
    public bool HasBrand => IsCard(PaymentMethod);

    private static bool IsCard(PaymentMethodType type) =>
        type is PaymentMethodType.CreditCard or PaymentMethodType.DebitCard or PaymentMethodType.StoreCard;

    /// <summary>Whether the store takes this method in these terms. A null brand is not checked.</summary>
    public Result CheckTerms(CardBrand? brand, int installments)
    {
        if (installments < 1 || installments > MaxInstallments)
            return Result.Failure(Error.Validation("payment.installments_not_accepted",
                $"Payment method '{Name}' accepts up to {MaxInstallments} installments."));

        if (brand is { } value && AcceptedBrands.Count > 0 && !AcceptedBrands.Contains(value))
            return Result.Failure(Error.Validation("payment.brand_not_accepted",
                $"Payment method '{Name}' does not accept {value}."));

        return Result.Success();
    }

    /// <summary>
    /// The fees the store pays when a sale is settled in these terms. Of each kind only the most specific
    /// applies: one for the brand beats one for any brand, then one for the installment count beats one for
    /// any count. Different kinds add up (2.5% of the acquirer + R$ 0.40 per transaction).
    /// </summary>
    public IReadOnlyList<PaymentFee> FeesFor(CardBrand? brand, int installments) =>
        Select(_fees, brand, installments);

    /// <summary>
    /// How much of the sale an amount charged with this method settles. The whole of it, unless the
    /// customer pays the fees: then what is left once they are taken. The terminal does the inverse,
    /// (due + fixed) / (1 - rate), to find what to charge.
    /// </summary>
    public decimal SettledBy(decimal chargedAmount, CardBrand? brand, int installments)
    {
        if (!PassFeesToCustomer)
            return chargedAmount;

        var fees = FeesFor(brand, installments);
        var months = Settlement.AnticipatedMonthsFor(installments);
        var settled = chargedAmount * (1m - fees.Sum(f => f.RateFor(months)))
                      - fees.Sum(f => f.FixedFor(months));
        return Math.Round(settled, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// The late fine and interest the customer owes on an installment of <paramref name="amount"/> paid
    /// <paramref name="daysLate"/> days late, as the method is configured now. Of each kind, one for the
    /// installment count beats one for any count; late charges have no brand.
    /// </summary>
    public decimal LateChargeOn(decimal amount, int installments, int daysLate)
    {
        if (daysLate <= 0)
            return 0m;

        var total = _fees
            .Where(f => f.IsLateCharge && f.Brand is null
                        && (f.Installments is null || f.Installments == installments))
            .GroupBy(KindOf)
            .Select(kind => kind.OrderByDescending(f => f.Installments.HasValue).First())
            .Sum(f => f.LateAmountOn(amount, daysLate));

        return Math.Round(total, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>At 100% no amount, however high, would leave anything for the store.</summary>
    private static bool CanBePassedOn(List<PaymentFee> fees, List<CardBrand> acceptedBrands, int maxInstallments,
        SettlementTerms terms)
    {
        var brands = (acceptedBrands.Count > 0 ? acceptedBrands : [.. Enum.GetValues<CardBrand>()])
            .Select(b => (CardBrand?)b).Append(null);

        return brands.All(brand => Enumerable.Range(1, maxInstallments)
            .All(count => Select(fees, brand, count).Sum(f => f.RateFor(terms.AnticipatedMonthsFor(count))) < 1m));
    }

    private static List<PaymentFee> Select(List<PaymentFee> fees, CardBrand? brand, int installments) =>
    [
        .. fees
            .Where(f => !f.IsLateCharge
                        && (f.Brand is null || f.Brand == brand)
                        && (f.Installments is null || f.Installments == installments))
            .GroupBy(KindOf)
            .Select(kind => kind
                .OrderByDescending(f => f.Brand.HasValue)
                .ThenByDescending(f => f.Installments.HasValue)
                .First()),
    ];

    /// <summary>A percentage and a fixed amount of the same type may coexist (2.5% + R$ 0.40). "Other" fees
    /// are told apart by their description.</summary>
    private static (PaymentFeeType, FeeValueType, string?) KindOf(PaymentFee fee) =>
        (fee.Type, fee.ValueType, fee.Type == PaymentFeeType.Other ? fee.Description?.ToUpperInvariant() : null);

    /// <summary>Idempotent — activating an already-active method is a no-op success (data-model.md).</summary>
    public Result Activate()
    {
        Active = true;
        return Result.Success();
    }

    /// <summary>
    /// Idempotent — deactivating an already-inactive method is a no-op success. Whether this would
    /// leave the tenant with zero active methods (FR-012) is a tenant-wide rule this entity cannot
    /// see on its own; it is enforced by the command handler before this method is ever called
    /// (research.md Decision 11).
    /// </summary>
    public Result Deactivate()
    {
        Active = false;
        return Result.Success();
    }

    private static Result ValidateDiscount(int discount)
    {
        if (discount < 0 || discount > 100)
            return Result.Failure(Error.Validation("payment.discount_out_of_range",
                "Discount must be between 0 and 100."));

        return Result.Success();
    }

    /// <summary>
    /// The default catalog every tenant starts with (FR-003), named in Portuguese; the store may rename
    /// them. Bank slip and "other" are not seeded: stores that use them add their own.
    /// </summary>
    public static IReadOnlyList<Payment> SeedDefaults(Guid tenantId) =>
    [
        Create(tenantId, "Dinheiro", PaymentMethodType.Cash, 1).Value,
        Create(tenantId, "Cartão de crédito", PaymentMethodType.CreditCard, DefaultCreditInstallments).Value,
        Create(tenantId, "Cartão de débito", PaymentMethodType.DebitCard, 1).Value,
        Create(tenantId, "Cartão da loja", PaymentMethodType.StoreCard, 1).Value,
        Create(tenantId, "Vale-presente", PaymentMethodType.GiftCard, 1).Value,
        Create(tenantId, "Pix (dinâmico)", PaymentMethodType.PixDynamic, 1).Value,
        Create(tenantId, "Cashback / crédito de fidelidade", PaymentMethodType.CashbackOrLoyalty, 1).Value,
        Create(tenantId, "Pix (estático)", PaymentMethodType.PixStatic, 1).Value,
        Create(tenantId, "Crédito na loja", PaymentMethodType.StoreCredit, 1).Value,
    ];
}
