using RoyalStore.Domain.Sales;
using RoyalStore.Infrastructure.Persistence.Repositories;
using RoyalStore.Infrastructure.Tests.Persistence;

namespace RoyalStore.Infrastructure.Tests.Fiscal;

/// <summary>Which sales the fiscal retry worker puts back in the queue.</summary>
public sealed class PendingInvoiceTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 12, 8, 15, 0, 0, DateTimeKind.Utc);

    private readonly RoyalStoreDatabase _database = new();
    private readonly Guid _tenant = Guid.NewGuid();

    public void Dispose() => _database.Dispose();

    private async Task<Guid> AddSaleAsync(Guid tenant, DateTime soldAt, InvoiceStatus status = InvoiceStatus.Pending)
    {
        var sale = Sale.Create(Guid.NewGuid(), tenant, null, null, null, 10m, 0, 0, 0, 0, 10m, 0, 0,
            FulfillmentMode.Pickup, "main", SaleAddress.Empty, null, soldAt, soldAt).Value;
        sale.UpdateFiscalStatus(status, null, null, null);
        await using var context = _database.Context(tenant);
        context.Sales.Add(sale);
        await context.SaveChangesAsync();
        return sale.Id;
    }

    private async Task<IReadOnlyList<Guid>> PendingAsync(int take = 10)
    {
        await using var context = _database.Context(_tenant);
        return await new SaleRepository(context).GetPendingInvoiceIdsAsync(Now.AddDays(-7), Now.AddMinutes(-2), take);
    }

    [Fact]
    public async Task Only_pending_sales_of_the_store_within_the_window_oldest_first()
    {
        var older = await AddSaleAsync(_tenant, Now.AddHours(-5));
        var newer = await AddSaleAsync(_tenant, Now.AddHours(-1));
        await AddSaleAsync(_tenant, Now.AddMinutes(-1));                        // still with the queue
        await AddSaleAsync(_tenant, Now.AddDays(-8));                           // too late for the SEFAZ
        await AddSaleAsync(_tenant, Now.AddHours(-2), InvoiceStatus.Authorized);
        await AddSaleAsync(_tenant, Now.AddHours(-2), InvoiceStatus.Rejected);
        await AddSaleAsync(Guid.NewGuid(), Now.AddHours(-3));                  // another store

        Assert.Equal([older, newer], await PendingAsync());
        Assert.Equal([older], await PendingAsync(take: 1));
    }
}
