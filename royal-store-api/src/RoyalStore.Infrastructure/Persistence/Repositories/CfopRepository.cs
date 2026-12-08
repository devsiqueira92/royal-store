using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Fiscal;

namespace RoyalStore.Infrastructure.Persistence.Repositories;

public sealed class CfopRepository(RoyalStoreContext context) : ICfopRepository
{
    public async Task<IReadOnlyDictionary<string, Cfop>> GetInForceAsync(
        IReadOnlyCollection<string> codes, DateOnly asOf, CancellationToken ct = default)
    {
        if (codes.Count == 0)
            return new Dictionary<string, Cfop>();

        var rows = await context.Cfops
            .AsNoTracking()
            .Where(x => codes.Contains(x.Code)
                && x.EffectiveStart <= asOf && (x.EffectiveEnd == null || x.EffectiveEnd >= asOf))
            .ToListAsync(ct);

        // Overlapping periods should not happen; if they do, the latest wording wins.
        return rows.GroupBy(x => x.Code)
            .ToDictionary(g => g.Key, g => g.MaxBy(x => x.EffectiveStart)!);
    }
}
