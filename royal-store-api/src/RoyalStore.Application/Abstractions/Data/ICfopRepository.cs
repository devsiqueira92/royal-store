using RoyalStore.Domain.Fiscal;

namespace RoyalStore.Application.Abstractions.Data;

/// <summary>The official CFOP table (read-only).</summary>
public interface ICfopRepository
{
    /// <summary>These codes as in force on <paramref name="asOf"/>, by code. The ones not in force are left out.</summary>
    Task<IReadOnlyDictionary<string, Cfop>> GetInForceAsync(
        IReadOnlyCollection<string> codes, DateOnly asOf, CancellationToken ct = default);
}
