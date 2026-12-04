using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RoyalStore.Application.Abstractions.Accounts;
using RoyalStore.Domain.Tenants;
using RoyalStore.Infrastructure.Persistence;

namespace RoyalStore.Infrastructure.Accounts;

/// <summary>
/// Executes the erasure behind an account deletion (068). Runs inside the caller's transaction on the
/// same DbContext, so a failure part-way leaves nothing half-deleted.
/// </summary>
/// <remarks>
/// System operation, reviewed under Constitution V: rows are selected by an explicit TenantId/UserId
/// predicate rather than the global query filter, because the set being erased includes AspNetUsers,
/// which carries no filter, and a filter-based delete could never be proven complete.
/// </remarks>
internal sealed class AccountDataPurger(RoyalStoreContext context, ILogger<AccountDataPurger> logger) : IAccountDataPurger
{
    public async Task PurgeTenantAsync(Guid tenantId, CancellationToken ct = default)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant id is required.", nameof(tenantId));

        var plan = TenantPurgePlan.Build(context.Model);
        var totalRows = 0;

        foreach (var table in plan)
        {
            var tenantColumn = PurgeTable.Quote(table.TenantColumn);

            // Identifiers come from the EF model (quoted), never from input; the tenant id is a parameter.
            foreach (var column in table.SelfReferenceColumns)
            {
                var unlink = $"UPDATE {table.QualifiedName} SET {PurgeTable.Quote(column)} = NULL WHERE {tenantColumn} = {{0}}";
                await context.Database.ExecuteSqlRawAsync(unlink, [tenantId], ct);
            }

            var delete = $"DELETE FROM {table.QualifiedName} WHERE {tenantColumn} = {{0}}";
            var rows = await context.Database.ExecuteSqlRawAsync(delete, [tenantId], ct);

            totalRows += rows;
            if (rows > 0)
                logger.LogInformation("Purged {RowCount} row(s) from {Table} for tenant {TenantId}.", rows, table.Table, tenantId);
        }

        var tenants = await context.Set<Tenant>().Where(t => t.Id == tenantId).ExecuteDeleteAsync(ct);

        logger.LogInformation(
            "Tenant {TenantId} purged: {TableCount} table(s) visited, {RowCount} row(s) and {TenantRows} tenant row deleted.",
            tenantId, plan.Count, totalRows, tenants);
    }

    public async Task PurgeUserAsync(string userId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("User id is required.", nameof(userId));

        // UserId is globally unique (FK to AspNetUsers.Id), so ignoring the tenant filter is safe.
        await context.UserSessions.IgnoreQueryFilters().Where(s => s.UserId == userId).ExecuteDeleteAsync(ct);
        await context.UserSecurityEvents.IgnoreQueryFilters().Where(e => e.UserId == userId).ExecuteDeleteAsync(ct);
        await context.UserPreferences.IgnoreQueryFilters().Where(p => p.UserId == userId).ExecuteDeleteAsync(ct);
        await context.NotificationDeliveries.IgnoreQueryFilters().Where(d => d.UserId == userId).ExecuteDeleteAsync(ct);
        await context.UserPermissionGrants.IgnoreQueryFilters().Where(g => g.UserId == userId).ExecuteDeleteAsync(ct);
        await context.Profiles.IgnoreQueryFilters().Where(p => p.UserId == userId).ExecuteDeleteAsync(ct);

        await context.Sellers.IgnoreQueryFilters()
            .Where(s => s.UserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, false), ct);

        await context.UserClaims.Where(c => c.UserId == userId).ExecuteDeleteAsync(ct);
        await context.UserLogins.Where(l => l.UserId == userId).ExecuteDeleteAsync(ct);
        await context.UserTokens.Where(t => t.UserId == userId).ExecuteDeleteAsync(ct);

        // The identity row stays (sales and cash shifts reference it) but stops identifying anyone.
        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        user?.Anonymize();

        logger.LogInformation("User {UserId} purged and anonymized.", userId);
    }
}
