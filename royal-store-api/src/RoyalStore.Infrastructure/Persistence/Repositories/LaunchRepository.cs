using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Launch;
using RoyalStore.Domain.Launch;
using RoyalStore.Infrastructure.Persistence.Encryption;

namespace RoyalStore.Infrastructure.Persistence.Repositories;

public sealed class LaunchRepository(RoyalStoreContext context) : ILaunchRepository
{
    private static readonly string EmailHash = BlindIndex.PropertyName(nameof(LaunchSignup.Email));
    private static readonly string PhoneHash = BlindIndex.PropertyName(nameof(LaunchSignup.Phone));

    public async Task AddVisitAsync(LaunchVisit visit, CancellationToken ct = default) =>
        await context.LaunchVisits.AddAsync(visit, ct);

    public async Task AddSignupAsync(LaunchSignup signup, CancellationToken ct = default) =>
        await context.LaunchSignups.AddAsync(signup, ct);

    public Task<bool> IsSignedUpAsync(string? email, string? phone, CancellationToken ct = default)
    {
        var emailHash = email is null ? null : context.ComputeBlindIndex<LaunchSignup>(nameof(LaunchSignup.Email), email);
        var phoneHash = phone is null ? null : context.ComputeBlindIndex<LaunchSignup>(nameof(LaunchSignup.Phone), phone);

        return context.LaunchSignups.AnyAsync(s =>
            (emailHash != null && EF.Property<string?>(s, EmailHash) == emailHash)
            || (phoneHash != null && EF.Property<string?>(s, PhoneHash) == phoneHash), ct);
    }

    public Task<LaunchSignup?> GetSignupAsync(Guid id, CancellationToken ct = default) =>
        context.LaunchSignups.FirstOrDefaultAsync(s => s.Id == id, ct);

    public void RemoveSignup(LaunchSignup signup) => context.LaunchSignups.Remove(signup);

    public async Task<IReadOnlyList<LaunchSignup>> GetSignupsPageAsync(
        LaunchSignupsCursor? after, int take, CancellationToken ct = default)
    {
        var query = context.LaunchSignups.AsNoTracking();

        // Keyset, as in the other lists. Npgsql only writes a zero-offset DateTimeOffset, hence ToUniversalTime.
        if (after is not null)
        {
            var afterAcceptedAt = after.AcceptedAt.ToUniversalTime();
            var afterId = after.Id;
            query = query.Where(s => EF.Functions.LessThan(
                ValueTuple.Create(s.AcceptedAt, s.Id), ValueTuple.Create(afterAcceptedAt, afterId)));
        }

        return await query
            .OrderByDescending(s => s.AcceptedAt)
            .ThenByDescending(s => s.Id)
            .Take(take)
            .ToListAsync(ct);
    }

    public async Task<LaunchStatsResponse> GetStatsAsync(CancellationToken ct = default) => new(
        await context.LaunchVisits.CountAsync(ct),
        await context.LaunchSignups.CountAsync(ct));
}
