using RoyalStore.Application.Abstractions.Fiscal;
using RoyalStore.Application.Fiscal;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Fiscal;
using RoyalStore.Domain.Sales;
using RoyalStore.Infrastructure.Fiscal.Focus;

namespace RoyalStore.Infrastructure.Fiscal;

/// <summary>Development stand-in: builds the real payload (so its validation runs) and pretends it was authorised.</summary>
public sealed class MockFiscalApiService : IFiscalApiService
{
    public async Task<FiscalResult> EmitInvoiceAsync(Sale sale, FiscalIssuer issuer, CancellationToken ct)
    {
        var payload = FocusNfceMapper.Map(sale, issuer, sendIbsCbsForSimples: false);
        if (payload.IsFailure)
            return FiscalResult.Failure(payload.Error.Message, isDefinitive: true);

        await Task.Delay(500, ct);
        return FiscalResult.Success($"https://mock.fiscal.api/receipt/{sale.Id}", $"MOCK{sale.Id:N}");
    }
}

/// <summary>Development stand-in for the company registration: accepts anything and hands out fake tokens.</summary>
public sealed class MockFiscalProviderRegistry : IFiscalProviderRegistry
{
    public Task<Result<FiscalProviderLink>> RegisterAsync(FiscalIssuer issuer, FiscalCertificate? certificate,
        NfceCsc? csc, CancellationToken ct) =>
        Task.FromResult<Result<FiscalProviderLink>>(new FiscalProviderLink(
            issuer.ProviderCompanyId ?? $"mock-{issuer.Cnpj}", "mock-production-token", "mock-homologation-token", null));
}
