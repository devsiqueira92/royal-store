using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Tenants;

namespace RoyalStore.Infrastructure.Persistence.Repositories;

public sealed class StoreSurveyRepository(RoyalStoreContext context) : IStoreSurveyRepository
{
    // The tenant query filter narrows the table to the current store, whose survey is unique.
    public Task<StoreSurvey?> GetCurrentAsync(CancellationToken ct = default) =>
        context.StoreSurveys.FirstOrDefaultAsync(ct);

    public async Task AddAsync(StoreSurvey survey, CancellationToken ct = default) =>
        await context.StoreSurveys.AddAsync(survey, ct);
}
