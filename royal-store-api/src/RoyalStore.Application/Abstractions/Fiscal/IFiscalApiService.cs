using RoyalStore.Application.Fiscal;
using RoyalStore.Domain.Fiscal;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Application.Abstractions.Fiscal;

/// <summary>Issues the NFC-e (model 65) of a sale at the fiscal provider.</summary>
public interface IFiscalApiService
{
    /// <param name="sale">With its items and payments loaded.</param>
    Task<FiscalResult> EmitInvoiceAsync(Sale sale, FiscalIssuer issuer, CancellationToken ct);
}
