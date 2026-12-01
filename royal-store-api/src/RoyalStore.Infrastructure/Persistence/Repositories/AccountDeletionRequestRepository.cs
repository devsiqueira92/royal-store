using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Accounts;

namespace RoyalStore.Infrastructure.Persistence.Repositories;

/// <summary>AccountDeletionRequest carries no query filter (system record), so every lookup here
/// names the user or tenant it is about explicitly.</summary>
public sealed class AccountDeletionRequestRepository(RoyalStoreContext context) : IAccountDeletionRequestRepository
{
    public async Task AddAsync(AccountDeletionRequest request, CancellationToken ct = default) =>
        await context.AccountDeletionRequests.AddAsync(request, ct);

    public async Task<AccountDeletionRequest?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await context.AccountDeletionRequests.FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<IReadOnlyList<AccountDeletionRequest>> GetByUserAsync(string userId, CancellationToken ct = default) =>
        await context.AccountDeletionRequests
            .AsNoTracking()
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.RequestedAt)
            .ToListAsync(ct);

    public async Task<AccountDeletionRequest?> GetPendingBlockingAsync(
        string userId, Guid tenantId, CancellationToken ct = default) =>
        await context.AccountDeletionRequests
            .Where(r => r.Status == AccountDeletionStatus.Scheduled)
            .Where(r => r.UserId == userId ||
                        (r.TenantId == tenantId && r.Scope == AccountDeletionScope.Tenant))
            .OrderBy(r => r.ScheduledFor)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<AccountDeletionRequest>> GetDueAsync(
        DateTimeOffset now, int limit, CancellationToken ct = default) =>
        await context.AccountDeletionRequests
            .AsNoTracking()
            .Where(r => r.Status == AccountDeletionStatus.Scheduled && r.ScheduledFor <= now)
            .OrderBy(r => r.ScheduledFor)
            .Take(limit)
            .ToListAsync(ct);
}
