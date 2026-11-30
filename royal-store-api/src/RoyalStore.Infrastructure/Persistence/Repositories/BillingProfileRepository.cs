using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Billing;

namespace RoyalStore.Infrastructure.Persistence.Repositories;

public sealed class BillingProfileRepository(RoyalStoreContext context) : IBillingProfileRepository
{
    // The tenant query filter narrows the table to the current store, whose profile is unique.
    public async Task<BillingProfile?> GetCurrentAsync(CancellationToken ct = default) =>
        await context.BillingProfiles.FirstOrDefaultAsync(ct);

    public async Task AddAsync(BillingProfile profile, CancellationToken ct = default) =>
        await context.BillingProfiles.AddAsync(profile, ct);
}
