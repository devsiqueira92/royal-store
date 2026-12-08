using Microsoft.EntityFrameworkCore;
using RoyalStore.Domain.Catalog;
using RoyalStore.Domain.Sales;
using RoyalStore.Infrastructure.Persistence.Repositories;
using RoyalStore.Infrastructure.Tests.Persistence;

namespace RoyalStore.Infrastructure.Tests.Fiscal;

/// <summary>A rejected NFC-e goes back to the queue with the line's fixed fiscal data, and nothing else changes.</summary>
public sealed class ReissueInvoiceTests : IDisposable
{
    private readonly RoyalStoreDatabase _database = new();
    private readonly Guid _tenant = Guid.NewGuid();

    public void Dispose() => _database.Dispose();

    private static SaleItemFiscalSnapshot Fiscal(string cfop) =>
        new("0", "61091000", null, cfop, "102", "49", null, null, null, false);

    private async Task<Guid> AddSaleAsync(InvoiceStatus status)
    {
        var sale = Sale.Create(Guid.NewGuid(), _tenant, null, null, null, 10m, 0, 0, 0, 0, 10m, 0, 0,
            FulfillmentMode.Pickup, "main", SaleAddress.Empty, null, DateTime.UtcNow, DateTime.UtcNow).Value;
        var item = SaleItem.Create(Guid.NewGuid(), _tenant, sale.Id, Guid.NewGuid(), Guid.NewGuid(), ItemType.Product,
            "Camiseta", "789", 1, 10m, 0m, 0m, new SaleItemCatalogSnapshot("M", "M", null, null, null, "UN"),
            Fiscal("6102"), SaleItemTaxRates.None).Value;
        Assert.True(sale.AddItem(item).IsSuccess);
        sale.UpdateFiscalStatus(status, null, null, status == InvoiceStatus.Rejected ? "the CFOP must be 5xxx" : null);

        await using var context = _database.Context(_tenant);
        // The line's product is not what is under test: no catalog behind it.
        await context.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = OFF");
        context.Sales.Add(sale);
        await context.SaveChangesAsync();
        return sale.Id;
    }

    [Fact]
    public async Task Rejected_sale_is_pending_again_with_the_fixed_fiscal_data()
    {
        var id = await AddSaleAsync(InvoiceStatus.Rejected);

        await using (var context = _database.Context(_tenant))
        {
            var sale = (await new SaleRepository(context).GetForInvoicingAsync(id))!;
            Assert.True(sale.ReopenInvoice().IsSuccess);
            Assert.True(sale.Items.Single().RefreshFiscal(Fiscal("5102"), ItemType.Product).IsSuccess);
            await context.SaveChangesAsync();
        }

        await using (var context = _database.Context(_tenant))
        {
            var sale = (await new SaleRepository(context).GetForInvoicingAsync(id))!;
            Assert.Equal((InvoiceStatus.Pending, null), (sale.FiscalStatus, sale.FiscalErrorMessage));
            var item = sale.Items.Single();
            Assert.Equal(("5102", "61091000", 10m), (item.Fiscal.Cfop, item.Fiscal.Ncm, item.TotalPrice));
        }
    }

    [Theory]
    [InlineData(InvoiceStatus.Pending)]
    [InlineData(InvoiceStatus.Authorized)]
    public async Task Only_a_rejection_can_be_reissued(InvoiceStatus status)
    {
        var id = await AddSaleAsync(status);

        await using var context = _database.Context(_tenant);
        var sale = (await new SaleRepository(context).GetForInvoicingAsync(id))!;

        Assert.Equal("sale.invoice_not_rejected", sale.ReopenInvoice().Error.Code);
    }

    [Fact]
    public void A_product_line_cannot_lose_its_ncm()
    {
        var item = SaleItem.Create(Guid.NewGuid(), _tenant, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            ItemType.Product, "Camiseta", null, 1, 10m, 0m, 0m,
            new SaleItemCatalogSnapshot("M", "M", null, null, null, "UN"), Fiscal("5102"), SaleItemTaxRates.None).Value;

        Assert.True(item.RefreshFiscal(Fiscal("5102") with { Ncm = null }, ItemType.Product).IsFailure);
        Assert.Equal("61091000", item.Fiscal.Ncm);
    }
}
