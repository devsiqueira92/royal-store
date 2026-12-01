using RoyalStore.Domain.Accounts;
using RoyalStore.Domain.Billing;
using RoyalStore.Domain.Identity;
using RoyalStore.Domain.Profiles;

namespace RoyalStore.Infrastructure.Tests.Accounts;

/// <summary>Factory methods and state transitions of the 068 account entities.</summary>
public sealed class AccountDomainTests
{
    private static readonly Guid Tenant = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 11, 28, 12, 0, 0, TimeSpan.Zero);
    private static readonly ClientDevice Device = new(DeviceType.Desktop, "Chrome", "Windows", "10.0.0.1");

    // --- AccountDeletionRequest ---

    [Fact]
    public void Deletion_is_due_only_after_the_grace_period()
    {
        var request = AccountDeletionRequest.Schedule(Tenant, "user-1", AccountDeletionScope.User, Now, TimeSpan.FromDays(30)).Value;

        Assert.Equal(Now.AddDays(30), request.ScheduledFor);
        Assert.False(request.IsDueAt(Now.AddDays(29)));
        Assert.True(request.IsDueAt(Now.AddDays(30)));
        Assert.True(request.Complete(Now.AddDays(29)).IsFailure);
        Assert.True(request.Complete(Now.AddDays(31)).IsSuccess);
        Assert.Equal(AccountDeletionStatus.Completed, request.Status);
    }

    [Fact]
    public void Tenant_deletion_blocks_every_user_of_the_store()
    {
        var request = AccountDeletionRequest.Schedule(Tenant, "admin", AccountDeletionScope.Tenant, Now, TimeSpan.FromDays(30)).Value;

        Assert.True(request.Blocks("admin"));
        Assert.True(request.Blocks("seller"));
    }

    [Fact]
    public void User_deletion_blocks_only_that_user_and_stops_once_cancelled()
    {
        var request = AccountDeletionRequest.Schedule(Tenant, "seller", AccountDeletionScope.User, Now, TimeSpan.FromDays(30)).Value;

        Assert.True(request.Blocks("seller"));
        Assert.False(request.Blocks("other"));

        Assert.True(request.Cancel(Now).IsSuccess);
        Assert.False(request.Blocks("seller"));
        Assert.True(request.Cancel(Now).IsFailure);
    }

    // --- BillingProfile ---

    private static BillingAddress Address() =>
        BillingAddress.Create("01310-100", "Av. Paulista", "1000", null, "Bela Vista", "São Paulo", "sp").Value;

    [Fact]
    public void Billing_profile_normalizes_documents()
    {
        var profile = BillingProfile.Create(Tenant, " Loja LTDA ", "11.222.333/0001-81", "110.042.490.114", " Fin@Loja.com ", Address()).Value;

        Assert.Equal("Loja LTDA", profile.LegalName);
        Assert.Equal("11222333000181", profile.Cnpj);
        Assert.Equal("110042490114", profile.StateRegistration);
        Assert.Equal("fin@loja.com", profile.FinanceEmail);
        Assert.Equal("SP", profile.Address.State);
        Assert.Equal("01310100", profile.Address.ZipCode);
    }

    [Theory]
    [InlineData("11.222.333/0001-82", "ISENTO")] // bad check digit
    [InlineData("11.222.333/0001-81", "ABC123")] // bad state registration
    public void Billing_profile_rejects_invalid_fiscal_data(string cnpj, string stateRegistration)
    {
        Assert.True(BillingProfile.Create(Tenant, "Loja", cnpj, stateRegistration, "fin@loja.com", Address()).IsFailure);
    }

    [Fact]
    public void Billing_address_requires_a_valid_state()
    {
        Assert.True(BillingAddress.Create("01310100", "Rua", "1", null, "Centro", "Cidade", "XX").IsFailure);
    }

    // --- UserPreferences ---

    [Fact]
    public void Preferences_reject_unknown_time_zones()
    {
        var result = UserPreferences.Create(Tenant, "user-1", NotificationChannels.Default, ProductNotifications.Default,
            ThemePreference.Dark, LanguagePreference.Pt, "Mars/Olympus_Mons", useLoyalty: true, maxInstallments: 12);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public void Preferences_update_replaces_every_setting()
    {
        var preferences = UserPreferences.Create(Tenant, "user-1", NotificationChannels.Default, ProductNotifications.Default,
            ThemePreference.System, LanguagePreference.Pt, "America/Sao_Paulo", useLoyalty: true, maxInstallments: 12).Value;

        var update = preferences.Update(new NotificationChannels(false, true, true), new ProductNotifications(true, true, false),
            ThemePreference.Dark, LanguagePreference.En, "America/Manaus", useLoyalty: false, maxInstallments: 6);

        Assert.True(update.IsSuccess);
        Assert.Equal(ThemePreference.Dark, preferences.Theme);
        Assert.Equal(LanguagePreference.En, preferences.Language);
        Assert.True(preferences.NotificationChannels.Whatsapp);
        Assert.True(preferences.ProductNotifications.WeeklyReports);
        Assert.Equal("America/Manaus", preferences.TimeZone);
        Assert.False(preferences.UseLoyalty);
        Assert.Equal(6, preferences.MaxInstallments);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(25)]
    public void Preferences_reject_installments_out_of_range(int maxInstallments)
    {
        var result = UserPreferences.Create(Tenant, "user-1", NotificationChannels.Default, ProductNotifications.Default,
            ThemePreference.Light, LanguagePreference.Pt, "America/Sao_Paulo", useLoyalty: true, maxInstallments);

        Assert.True(result.IsFailure);
    }

    // --- UserSession ---

    [Fact]
    public void Revoked_session_cannot_be_extended()
    {
        var session = UserSession.Start(Tenant, "user-1", Device, Now).Value;
        Assert.True(session.Extend(Now.AddHours(1), Device, Now).IsSuccess);
        Assert.True(session.IsActiveAt(Now.AddMinutes(30)));

        session.Revoke(Now.AddMinutes(10));

        Assert.False(session.IsActiveAt(Now.AddMinutes(30)));
        Assert.True(session.Extend(Now.AddHours(2), Device, Now).IsFailure);
    }

    // --- Profile ---

    [Fact]
    public void Personal_data_keeps_the_document_when_none_is_sent()
    {
        var profile = Profile.CreateStub(Tenant, "user-1").Value;
        var today = DateOnly.FromDateTime(Now.UtcDateTime);

        Assert.True(profile.UpdatePersonalData("Ana Souza", "Ana", "529.982.247-25", "(11) 98765-4321", new DateOnly(1990, 5, 1), today).IsSuccess);
        Assert.True(profile.UpdatePersonalData("Ana Souza", null, null, null, null, today).IsSuccess);

        Assert.Equal("52998224725", profile.Document);
        Assert.Null(profile.Phone);
        Assert.Null(profile.DisplayName);
    }

    [Fact]
    public void Personal_data_accepts_a_cnpj_alphanumeric_included()
    {
        var profile = Profile.CreateStub(Tenant, "user-1").Value;
        var today = DateOnly.FromDateTime(Now.UtcDateTime);

        Assert.True(profile.UpdatePersonalData("Loja Ana", null, "12.abc.345/01de-35", null, null, today).IsSuccess);
        Assert.Equal("12ABC34501DE35", profile.Document);

        Assert.True(profile.UpdatePersonalData("Loja Ana", null, "12.345.678/0001-00", null, null, today).IsFailure);
    }

    [Fact]
    public void Personal_data_rejects_future_birth_dates()
    {
        var profile = Profile.CreateStub(Tenant, "user-1").Value;
        var today = DateOnly.FromDateTime(Now.UtcDateTime);

        Assert.True(profile.UpdatePersonalData("Ana", null, null, null, today.AddDays(1), today).IsFailure);
    }
}
