using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RoyalStore.Domain.Catalog;
using RoyalStore.Infrastructure.Persistence;

namespace RoyalStore.Infrastructure.Seed;

/// <summary>
/// One-time backfill of the default units of measure for tenants that existed before they were seeded.
/// New tenants get theirs inside RegisterTenantCommandHandler, in the same transaction as the tenant itself.
/// A tenant with any unit already is left alone: it chose its own list.
/// </summary>
public static class UnitMeasureOptionSeeder
{
    public static async Task SeedDefaultsForExistingTenantsAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILogger<RoyalStoreContext>>();

        try
        {
            var context = services.GetRequiredService<RoyalStoreContext>();

            // Tenants carries no query filter, so this reads every store — which is the point.
            var tenantIds = await context.Tenants.Select(t => t.Id).ToListAsync();

            // Startup has no tenant: without IgnoreQueryFilters the filter would match nothing and
            // every tenant would be re-seeded on every boot.
            var seededTenantIds = await context.UnitMeasureOptions
                .IgnoreQueryFilters()
                .Select(o => o.TenantId)
                .Distinct()
                .ToListAsync();

            var missing = tenantIds.Except(seededTenantIds).ToList();
            if (missing.Count == 0)
            {
                logger.LogInformation(
                    "Unit of measure backfill: nothing to do, {TenantCount} tenants already seeded.",
                    tenantIds.Count);
                return;
            }

            foreach (var tenantId in missing)
                await context.UnitMeasureOptions.AddRangeAsync(UnitMeasureOption.SeedDefaults(tenantId));

            await context.SaveChangesAsync();

            logger.LogInformation(
                "Unit of measure backfill: seeded defaults for {SeededTenantCount} tenants.",
                missing.Count);
        }
        catch (Exception ex)
        {
            // Never block startup over a backfill: the failure is visible in the log.
            logger.LogError(ex, "Failed to backfill default units of measure.");
        }
    }
}
