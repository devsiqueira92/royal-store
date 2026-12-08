using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Fiscal;

namespace RoyalStore.Infrastructure.Persistence.Repositories;

public sealed class FiscalIssuerRepository(RoyalStoreContext context) : IFiscalIssuerRepository
{
    // The tenant query filter narrows the table to the current store, whose issuer is unique.
    public async Task<FiscalIssuer?> GetCurrentAsync(CancellationToken ct = default) =>
        await context.FiscalIssuers.FirstOrDefaultAsync(ct);

    public async Task AddAsync(FiscalIssuer issuer, CancellationToken ct = default) =>
        await context.FiscalIssuers.AddAsync(issuer, ct);
}
