namespace RoyalStore.Application.Abstractions.Fiscal;

/// <summary>A sale waiting for its NFC-e. Carries the tenant: the worker has no request to take it from.</summary>
public sealed record FiscalReceiptJob(Guid TenantId, Guid SaleId);

public interface IFiscalReceiptQueue
{
    ValueTask QueueSaleAsync(Guid tenantId, Guid saleId, CancellationToken ct = default);
    IAsyncEnumerable<FiscalReceiptJob> DequeueAsync(CancellationToken ct);
}
