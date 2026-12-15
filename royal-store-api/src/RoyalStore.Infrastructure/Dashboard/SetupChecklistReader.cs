using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Dashboard.DTOs;
using RoyalStore.Infrastructure.Persistence;

namespace RoyalStore.Infrastructure.Dashboard;

/// <summary>Tenant scoping comes from the context's global query filters. Sequential: one context, one query at a time.</summary>
public sealed class SetupChecklistReader(RoyalStoreContext context) : ISetupChecklistReader
{
    public async Task<SetupChecklistResponse> GetAsync(string userId, CancellationToken ct = default)
    {
        var hasProfileDocument = await context.Profiles.AsNoTracking()
            .AnyAsync(p => p.UserId == userId && p.Document != null && p.Document != "", ct);
        var hasIbsCbsRule = await context.IbsCbsRules.AsNoTracking().AnyAsync(ct);
        var hasTaxProfile = await context.TaxProfileTemplates.AsNoTracking().AnyAsync(t => t.IsActive, ct);
        var hasCategory = await context.Categories.AsNoTracking().AnyAsync(ct);
        var hasProduct = await context.Products.AsNoTracking().AnyAsync(ct);
        var hasBillingDetails = await context.BillingProfiles.AsNoTracking().AnyAsync(ct);

        return new SetupChecklistResponse(
            hasProfileDocument, hasIbsCbsRule, hasTaxProfile, hasCategory, hasProduct, hasBillingDetails);
    }
}
