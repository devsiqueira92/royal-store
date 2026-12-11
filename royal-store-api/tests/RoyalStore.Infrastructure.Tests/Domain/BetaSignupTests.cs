using RoyalStore.Domain.Common;
using RoyalStore.Domain.Tenants;

namespace RoyalStore.Infrastructure.Tests.Domain;

/// <summary>Beta sign-up: the owner's contact consent and the onboarding survey.</summary>
public sealed class BetaSignupTests
{
    private static Tenant NewTenant() => Tenant.Create("Loja Teste", "11222333000181", DocumentType.CNPJ).Value;

    [Fact]
    public void Consent_records_the_version_on_screen_and_when()
    {
        var tenant = NewTenant();
        var now = DateTimeOffset.UtcNow;

        var result = tenant.AcceptContactConsent(ContactConsentTerms.Current.Version, now);

        Assert.True(result.IsSuccess);
        Assert.Equal(ContactConsentTerms.Current.Version, tenant.ContactConsentVersion);
        Assert.Equal(now, tenant.ContactConsentAcceptedAt);
    }

    [Fact]
    public void Sign_up_without_consent_is_refused()
    {
        var result = NewTenant().AcceptContactConsent(null, DateTimeOffset.UtcNow);

        Assert.Equal("registration.consent_required", result.Error.Code);
    }

    [Fact]
    public void Consent_to_another_text_is_refused()
    {
        var result = NewTenant().AcceptContactConsent(ContactConsentTerms.Current.Version + 1, DateTimeOffset.UtcNow);

        Assert.Equal(ErrorType.Conflict, result.Error.Type);
    }

    [Fact]
    public void Current_system_is_kept_only_when_the_store_uses_one()
    {
        var survey = StoreSurvey.Create(Guid.NewGuid(), StoreSegment.Clothing, InventoryControlMethod.Spreadsheet,
            usesManagementSystem: false, " Bling ", AcquisitionChannel.SocialMedia).Value;
        Assert.Null(survey.CurrentSystem);

        survey.Update(StoreSegment.Clothing, InventoryControlMethod.ManagementSystem, usesManagementSystem: true,
            " Bling ", AcquisitionChannel.Referral);
        Assert.Equal("Bling", survey.CurrentSystem);
    }

    [Fact]
    public void Survey_refuses_an_answer_that_is_not_an_option()
    {
        var result = StoreSurvey.Create(Guid.NewGuid(), (StoreSegment)99, InventoryControlMethod.Paper, false, null,
            AcquisitionChannel.Google);

        Assert.Equal("store_survey.invalid_answer", result.Error.Code);
    }
}
