using RoyalStore.Application.Abstractions.Fiscal;

namespace RoyalStore.Infrastructure.Fiscal;

/// <summary>The queue while <c>Features:Fiscal</c> is off: a sale is not sent to the provider, and its NFC-e stays
/// pending. Turned on later, the retry worker picks up only the pending sales younger than its MaxAgeDays.</summary>
public sealed class DisabledFiscalReceiptQueue : IFiscalReceiptQueue
{
    public ValueTask QueueSaleAsync(Guid tenantId, Guid saleId, CancellationToken ct = default) => ValueTask.CompletedTask;

    public IAsyncEnumerable<FiscalReceiptJob> DequeueAsync(CancellationToken ct) => AsyncEnumerable.Empty<FiscalReceiptJob>();
}
