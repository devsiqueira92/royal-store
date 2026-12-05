using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Launch;
using RoyalStore.Domain.Launch;
using RoyalStore.Infrastructure.Persistence;
using RoyalStore.Infrastructure.Persistence.Repositories;
using RoyalStore.Infrastructure.Tests.Persistence;

namespace RoyalStore.Infrastructure.Tests.Launch;

/// <summary>The public launch page: what it counts, who it keeps and on which proof.</summary>
public sealed class LaunchTests : IDisposable
{
    private static readonly int Version = LaunchTerms.Current.Version;
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 15, 0, 0, TimeSpan.Zero);

    private readonly RoyalStoreDatabase _database = new();

    public void Dispose() => _database.Dispose();

    private static LaunchPublicRequestsHandler Public(RoyalStoreContext context, ILaunchRepository? repository = null) =>
        new(repository ?? new LaunchRepository(context), context,
            new RoyalStoreDatabase.UniqueDetector("LaunchSignups.EmailHash"), TimeProvider.System);

    private async Task<bool> SignUpAsync(string? email, string? phone, string store = "Loja da Ana")
    {
        await using var context = _database.Context(Guid.NewGuid());
        return (await Public(context).Handle(new SignUpForLaunchCommand(store, email, phone, Version), default)).IsSuccess;
    }

    private async Task<LaunchStatsResponse> StatsAsync()
    {
        await using var context = _database.Context(Guid.NewGuid());
        return await new LaunchRepository(context).GetStatsAsync();
    }

    [Fact]
    public void A_signup_keeps_the_contact_normalized_and_the_proof_of_the_consent()
    {
        var signup = LaunchSignup.Create(" Loja da Ana ", " Ana@Loja.com ", "(11) 98765-4321", Version, Now).Value;

        Assert.Equal(("Loja da Ana", "ana@loja.com", "11987654321"), (signup.StoreName, signup.Email, signup.Phone));
        Assert.Equal((Version, Now), (signup.TermsVersion, signup.AcceptedAt));
    }

    [Theory]
    [InlineData(" ", "a@b.com", null, "launch.store_name_invalid")]
    [InlineData("Loja", " ", "", "launch.contact_required")]
    [InlineData("Loja", "a@b", null, "launch.email_invalid")]
    [InlineData("Loja", "a b@c.com", null, "launch.email_invalid")]
    [InlineData("Loja", null, "987654321", "launch.phone_invalid")]
    [InlineData("Loja", null, "11887654321", "launch.phone_invalid")]
    [InlineData("Loja", "a@b.com", "abc", "launch.phone_invalid")]
    public void Wrong_data_is_refused(string store, string? email, string? phone, string code) =>
        Assert.Equal(code, LaunchSignup.Create(store, email, phone, Version, Now).Error.Code);

    [Fact]
    public void Without_the_consent_to_the_current_text_nothing_is_kept()
    {
        Assert.Equal("launch.consent_required", LaunchSignup.Create("Loja", "a@b.com", null, null, Now).Error.Code);
        Assert.Equal("launch.terms_outdated",
            LaunchSignup.Create("Loja", "a@b.com", null, Version + 1, Now).Error.Code);
    }

    [Fact]
    public async Task Visits_and_signups_are_counted_apart()
    {
        await using (var context = _database.Context(Guid.NewGuid()))
        {
            Assert.True((await Public(context).Handle(new RegisterLaunchVisitCommand(), default)).IsSuccess);
            Assert.True((await Public(context).Handle(new RegisterLaunchVisitCommand(), default)).IsSuccess);
        }

        Assert.True(await SignUpAsync("ana@loja.com", null));

        Assert.Equal(new LaunchStatsResponse(2, 1), await StatsAsync());
    }

    [Fact]
    public async Task The_same_contact_signs_up_once_and_gets_the_same_answer()
    {
        Assert.True(await SignUpAsync("ana@loja.com", "11987654321"));
        Assert.True(await SignUpAsync("ANA@loja.com", null, "Outra"));
        Assert.True(await SignUpAsync(null, "(11) 98765-4321", "Outra"));
        // Two people without a phone, or without an email, are not the same one.
        Assert.True(await SignUpAsync("bia@loja.com", null));
        Assert.True(await SignUpAsync(null, "1133334444"));

        Assert.Equal(3, (await StatsAsync()).Signups);
        await using var context = _database.Context(Guid.NewGuid());
        Assert.DoesNotContain("Outra", await context.LaunchSignups.Select(s => s.StoreName).ToListAsync());
    }

    [Fact]
    public async Task Two_at_once_are_still_one()
    {
        Assert.True(await SignUpAsync("ana@loja.com", null));

        await using var context = _database.Context(Guid.NewGuid());
        // As the second request sees it when the first has not been saved yet.
        var blind = Fakes.Fake<ILaunchRepository>(
            (nameof(ILaunchRepository.IsSignedUpAsync), _ => Task.FromResult(false)),
            (nameof(ILaunchRepository.AddSignupAsync), args =>
            {
                context.LaunchSignups.Add((LaunchSignup)args[0]!);
                return Task.CompletedTask;
            }));

        Assert.True((await Public(context, blind).Handle(
            new SignUpForLaunchCommand("Loja", "ana@loja.com", null, Version), default)).IsSuccess);
        Assert.Equal(1, (await StatsAsync()).Signups);
    }

    [Fact]
    public async Task Cancelling_erases_the_signup()
    {
        await SignUpAsync("ana@loja.com", null);

        await using var context = _database.Context(Guid.NewGuid());
        var id = (await context.LaunchSignups.SingleAsync()).Id;
        var handler = new LaunchAdminRequestsHandler(new LaunchRepository(context), context);

        Assert.True((await handler.Handle(new DeleteLaunchSignupCommand(id), default)).IsSuccess);
        Assert.Equal("launch.signup_not_found",
            (await handler.Handle(new DeleteLaunchSignupCommand(id), default)).Error.Code);
        Assert.Equal(0, (await StatsAsync()).Signups);
    }

    [Fact]
    public void A_published_text_never_changes()
    {
        // By version. People accepted exactly these words: to say something else, publish another version and add its
        // hash at the end.
        string[] hashes = ["DE643C881E63B8C94AF1B875792986ABE59C0FD6F341CC9D77751EF1B84B54EF"];

        Assert.Equal(hashes, LaunchTerms.Published
            .Select(t => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(t.Text)))));
        Assert.Equal(Enumerable.Range(1, hashes.Length), LaunchTerms.Published.Select(t => t.Version));
    }
}
