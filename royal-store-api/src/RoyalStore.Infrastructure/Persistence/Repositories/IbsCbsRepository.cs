using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Fiscal;

namespace RoyalStore.Infrastructure.Persistence.Repositories;

public sealed class IbsCbsRepository(RoyalStoreContext context) : IIbsCbsRepository
{
    public async Task<IReadOnlyList<IbsCbsCst>> GetCstsAsync(DateOnly asOf, CancellationToken ct = default) =>
        await context.IbsCbsCsts
            .AsNoTracking()
            .Where(x => x.EffectiveStart <= asOf && (x.EffectiveEnd == null || x.EffectiveEnd >= asOf))
            .OrderBy(x => x.Code)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<IbsCbsClassification>> GetClassificationsAsync(
        DateOnly asOf, string? cstCode = null, CancellationToken ct = default) =>
        Latest(await InForce(asOf).Where(x => cstCode == null || x.CstCode == cstCode).ToListAsync(ct));

    public async Task<IReadOnlyDictionary<string, IbsCbsClassification>> GetClassificationsByCodeAsync(
        IReadOnlyCollection<string> codes, DateOnly asOf, CancellationToken ct = default) =>
        codes.Count == 0
            ? new Dictionary<string, IbsCbsClassification>()
            : Latest(await InForce(asOf).Where(x => codes.Contains(x.Code)).ToListAsync(ct)).ToDictionary(x => x.Code);

    public Task<bool> IsUsableFromAsync(string classificationCode, DateOnly asOf, CancellationToken ct = default) =>
        context.IbsCbsClassifications.AnyAsync(
            x => x.Code == classificationCode && (x.EffectiveEnd == null || x.EffectiveEnd >= asOf), ct);

    public async Task<IReadOnlyList<IbsCbsRule>> GetRulesAsync(
        FiscalOperation? operation = null, CancellationToken ct = default) =>
        await context.IbsCbsRules
            .AsNoTracking()
            .Where(x => operation == null || x.Operation == operation)
            .OrderBy(x => x.Operation)
            .ThenBy(x => x.NcmPrefix)
            .ThenBy(x => x.Id)
            .ToListAsync(ct);

    public Task<IbsCbsRule?> GetRuleAsync(Guid id, CancellationToken ct = default) =>
        context.IbsCbsRules.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task AddRuleAsync(IbsCbsRule rule, CancellationToken ct = default) =>
        await context.IbsCbsRules.AddAsync(rule, ct);

    public void RemoveRule(IbsCbsRule rule) => context.IbsCbsRules.Remove(rule);

    private IQueryable<IbsCbsClassification> InForce(DateOnly asOf) =>
        context.IbsCbsClassifications
            .AsNoTracking()
            .Where(x => x.EffectiveStart <= asOf && (x.EffectiveEnd == null || x.EffectiveEnd >= asOf));

    // Two periods of a code overlap when the older row was not closed: the newer one is what is in force.
    private static List<IbsCbsClassification> Latest(IEnumerable<IbsCbsClassification> rows) =>
        rows
            .GroupBy(x => x.Code)
            .Select(periods => periods.MaxBy(x => x.EffectiveStart)!)
            .OrderBy(x => x.Code, StringComparer.Ordinal)
            .ToList();
}
