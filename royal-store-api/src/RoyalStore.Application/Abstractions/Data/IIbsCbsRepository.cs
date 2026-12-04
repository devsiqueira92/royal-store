using RoyalStore.Domain.Fiscal;

namespace RoyalStore.Application.Abstractions.Data;

/// <summary>The official CST and cClassTrib tables (read-only) and the store's rules that choose between them.</summary>
public interface IIbsCbsRepository
{
    /// <summary>In force on <paramref name="asOf"/>, by code.</summary>
    Task<IReadOnlyList<IbsCbsCst>> GetCstsAsync(DateOnly asOf, CancellationToken ct = default);

    /// <summary>In force on <paramref name="asOf"/>, by code, one row for each code. Only those of
    /// <paramref name="cstCode"/> when it is given.</summary>
    Task<IReadOnlyList<IbsCbsClassification>> GetClassificationsAsync(
        DateOnly asOf, string? cstCode = null, CancellationToken ct = default);

    /// <summary>Same, for these codes. The ones not in force are left out.</summary>
    Task<IReadOnlyDictionary<string, IbsCbsClassification>> GetClassificationsByCodeAsync(
        IReadOnlyCollection<string> codes, DateOnly asOf, CancellationToken ct = default);

    /// <summary>Whether the code is in force on <paramref name="asOf"/> or will be.</summary>
    Task<bool> IsUsableFromAsync(string classificationCode, DateOnly asOf, CancellationToken ct = default);

    Task<IReadOnlyList<IbsCbsRule>> GetRulesAsync(FiscalOperation? operation = null, CancellationToken ct = default);
    Task<IbsCbsRule?> GetRuleAsync(Guid id, CancellationToken ct = default);
    Task AddRuleAsync(IbsCbsRule rule, CancellationToken ct = default);
    void RemoveRule(IbsCbsRule rule);
}
