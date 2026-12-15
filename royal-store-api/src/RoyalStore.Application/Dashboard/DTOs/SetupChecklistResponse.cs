namespace RoyalStore.Application.Dashboard.DTOs;

/// <summary>Which first-setup tasks the store and the signed-in user have already done (home page).</summary>
public sealed record SetupChecklistResponse(
    bool HasProfileDocument,
    bool HasIbsCbsRule,
    bool HasTaxProfile,
    bool HasCategory,
    bool HasProduct,
    bool HasBillingDetails);
