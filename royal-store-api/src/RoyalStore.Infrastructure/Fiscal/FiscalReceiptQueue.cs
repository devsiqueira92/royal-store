using System.Threading.Channels;
using RoyalStore.Application.Abstractions.Fiscal;

namespace RoyalStore.Infrastructure.Fiscal;

public sealed class FiscalReceiptQueue : IFiscalReceiptQueue
{
    private readonly Channel<FiscalReceiptJob> _channel = Channel.CreateUnbounded<FiscalReceiptJob>();

    public ValueTask QueueSaleAsync(Guid tenantId, Guid saleId, CancellationToken ct = default)
    {
        _channel.Writer.TryWrite(new FiscalReceiptJob(tenantId, saleId));
        return ValueTask.CompletedTask;
    }

    public IAsyncEnumerable<FiscalReceiptJob> DequeueAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);
}
