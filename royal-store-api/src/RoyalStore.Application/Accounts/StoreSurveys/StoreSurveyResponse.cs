using RoyalStore.Application.Accounts.Common;
using RoyalStore.Domain.Tenants;

namespace RoyalStore.Application.Accounts.StoreSurveys;

/// <summary>The onboarding survey answers. Enums travel as camelCase names (see <see cref="ApiNames"/>).</summary>
public sealed record StoreSurveyResponse(
    string Segment,
    string InventoryControl,
    bool UsesManagementSystem,
    string? CurrentSystem,
    string AcquisitionChannel)
{
    public static StoreSurveyResponse From(StoreSurvey survey) => new(
        ApiNames.Of(survey.Segment),
        ApiNames.Of(survey.InventoryControl),
        survey.UsesManagementSystem,
        survey.CurrentSystem,
        ApiNames.Of(survey.AcquisitionChannel));
}
