using RoyalStore.Domain.Fiscal;

namespace RoyalStore.Application.Abstractions.Data;

public interface IFiscalIssuerRepository
{
    /// <summary>The current store's issuer, or null while it has not been set up.</summary>
    Task<FiscalIssuer?> GetCurrentAsync(CancellationToken ct = default);

    Task AddAsync(FiscalIssuer issuer, CancellationToken ct = default);
}
