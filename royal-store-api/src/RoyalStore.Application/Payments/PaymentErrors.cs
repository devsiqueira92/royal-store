using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Payments;

/// <summary>Application-level payment method refusals.</summary>
public static class PaymentErrors
{
    /// <summary>Unique index that guards the name; the EF configuration uses the same constant.</summary>
    public const string NameIndex = "IX_Payments_TenantId_NormalizedName";

    public static readonly Error NotFound =
        Error.NotFound("payment.not_found", "Payment method not found.");

    public static readonly Error NameTaken =
        Error.Conflict("payment.name_taken", "Another payment method of this store already has this name.");

    public static readonly Error TypeInUse =
        Error.Conflict("payment.type_in_use",
            "This payment method already has sales, so its type cannot change. Deactivate it and create another one.");
}
