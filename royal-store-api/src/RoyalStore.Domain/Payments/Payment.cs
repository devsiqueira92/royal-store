using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Payments;

/// <summary>
/// One way a tenant can receive payment (e.g., Cash, Pix, Credit Card). Tenant-scoped and never
/// deleted — only activated/deactivated — so a sale that references one always resolves to a valid
/// record, even years later (FR-004, FR-009). The method (<see cref="PaymentMethodType"/>, translated
/// by clients) and fiscal code are fixed at seed time;
/// only <see cref="Discount"/> and <see cref="Active"/> are ever editable (data-model.md §Payment).
/// </summary>
public sealed class Payment : Entity, IAuditableEntity
{
    public Guid TenantId { get; private set; }
    public PaymentMethodType PaymentMethod { get; private set; }
    public string PaymentType { get; private set; } = string.Empty;
    public int Discount { get; private set; }
    public bool Active { get; private set; }

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    private Payment() : base(Guid.NewGuid()) { }

    private Payment(Guid id, Guid tenantId, PaymentMethodType paymentMethod, string paymentType, int discount, bool active)
        : base(id)
    {
        TenantId = tenantId;
        PaymentMethod = paymentMethod;
        PaymentType = paymentType;
        Discount = discount;
        Active = active;
    }

    public static Result<Payment> Create(Guid tenantId, PaymentMethodType paymentMethod, string paymentType, int discount = 0)
    {
        if (tenantId == Guid.Empty)
            return Error.Validation("payment.tenant_required", "Tenant identifier is required.");

        if (!Enum.IsDefined(paymentMethod))
            return Error.Validation("payment.method_invalid", "Payment method is invalid.");

        if (string.IsNullOrWhiteSpace(paymentType))
            return Error.Validation("payment.type_required", "Fiscal payment type code is required.");

        paymentType = paymentType.Trim();
        if (paymentType.Length != 2)
            return Error.Validation("payment.type_invalid_length", "Fiscal payment type code must be exactly 2 characters.");

        var discountCheck = ValidateDiscount(discount);
        if (discountCheck.IsFailure)
            return discountCheck.Error;

        return new Payment(Guid.NewGuid(), tenantId, paymentMethod, paymentType, discount, active: true);
    }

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

    public Result UpdateDiscount(int discount)
    {
        var discountCheck = ValidateDiscount(discount);
        if (discountCheck.IsFailure)
            return discountCheck;

        Discount = discount;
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
    /// The default catalog every tenant starts with (FR-003). Only the fiscal-code-backed methods
    /// are seeded — "split" and "bank slip" have no corresponding code and are deliberately omitted
    /// (spec.md Clarifications; research.md Decision 2). Called both when a new tenant registers and,
    /// once, to backfill every tenant that already existed when this feature shipped.
    /// </summary>
    public static IReadOnlyList<Payment> SeedDefaults(Guid tenantId) =>
    [
        Create(tenantId, PaymentMethodType.Cash, Code(FiscalPaymentType.Cash)).Value,
        Create(tenantId, PaymentMethodType.CreditCard, Code(FiscalPaymentType.CreditCard)).Value,
        Create(tenantId, PaymentMethodType.DebitCard, Code(FiscalPaymentType.DebitCard)).Value,
        Create(tenantId, PaymentMethodType.StoreCard, Code(FiscalPaymentType.StoreCard)).Value,
        Create(tenantId, PaymentMethodType.GiftCard, Code(FiscalPaymentType.GiftCard)).Value,
        Create(tenantId, PaymentMethodType.PixDynamic, Code(FiscalPaymentType.PixDynamic)).Value,
        Create(tenantId, PaymentMethodType.CashbackOrLoyalty, Code(FiscalPaymentType.CashbackOrLoyalty)).Value,
        Create(tenantId, PaymentMethodType.PixStatic, Code(FiscalPaymentType.PixStatic)).Value,
        Create(tenantId, PaymentMethodType.StoreCredit, Code(FiscalPaymentType.StoreCredit)).Value,
    ];

    private static string Code(FiscalPaymentType type) => ((int)type).ToString("D2");
}
