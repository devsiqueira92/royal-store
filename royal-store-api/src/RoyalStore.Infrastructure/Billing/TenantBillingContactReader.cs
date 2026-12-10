using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Domain.Const;
using RoyalStore.Infrastructure.Persistence;

namespace RoyalStore.Infrastructure.Billing;

/// <summary>
/// Reads the owner's e-mail from Identity. Every query names the tenant it reads, so it does not depend on the
/// ambient tenant filter (Identity users carry none).
/// </summary>
public sealed class TenantBillingContactReader(RoyalStoreContext context) : ITenantBillingContactReader
{
    public async Task<string?> GetBillingEmailAsync(Guid tenantId, CancellationToken ct = default)
    {
        var admins = await (
            from user in context.Users
            join userRole in context.UserRoles on user.Id equals userRole.UserId
            join role in context.Roles on userRole.RoleId equals role.Id
            where user.TenantId == tenantId && role.Name == Role.Admin && user.Email != null
            select new { user.Id, user.Email }).ToListAsync(ct);

        if (admins.Count > 0)
        {
            var ids = admins.Select(a => a.Id).ToList();
            var since = await context.Profiles
                .IgnoreQueryFilters()
                .Where(p => p.TenantId == tenantId && ids.Contains(p.UserId))
                .Select(p => new { p.UserId, p.CreatedAt })
                .ToDictionaryAsync(p => p.UserId, p => p.CreatedAt, ct);

            // The first admin is the one who registered the store.
            return admins
                .OrderBy(a => since.TryGetValue(a.Id, out var at) ? at : DateTimeOffset.MaxValue)
                .ThenBy(a => a.Email, StringComparer.Ordinal)
                .First().Email;
        }

        return await context.BillingProfiles
            .IgnoreQueryFilters()
            .Where(p => p.TenantId == tenantId)
            .Select(p => p.FinanceEmail)
            .FirstOrDefaultAsync(ct);
    }
}
