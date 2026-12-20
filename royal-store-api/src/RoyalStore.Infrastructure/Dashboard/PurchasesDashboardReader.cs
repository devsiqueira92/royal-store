using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Catalog;
using RoyalStore.Domain.Purchases;
using RoyalStore.Infrastructure.Persistence;

namespace RoyalStore.Infrastructure.Dashboard;

/// <summary>
/// Narrow, untracked projections for the purchases dashboard (074 phase 4). Tenant scoping comes
/// from the context's global query filters; the <c>(TenantId, PurchaseDate)</c> index serves the window.
/// </summary>
public sealed class PurchasesDashboardReader(RoyalStoreContext context) : IPurchasesDashboardReader
{
    public async Task<IReadOnlyList<DashboardPurchaseRow>> GetReceivedPurchasesAsync(
        DateOnly fromDate, DateOnly toDate, CancellationToken ct = default) =>
        await (
                from purchase in context.Purchases.AsNoTracking()
                join supplier in context.Suppliers.AsNoTracking() on purchase.SupplierId equals (Guid?)supplier.Id into suppliers
                from supplier in suppliers.DefaultIfEmpty()
                where purchase.Status == PurchaseStatus.Received
                      && purchase.PurchaseDate >= fromDate
                      && purchase.PurchaseDate < toDate
                select new DashboardPurchaseRow(
                    purchase.Id,
                    purchase.PurchaseDate,
                    purchase.SupplierId,
                    supplier != null ? supplier.Name : null,
                    purchase.Freight,
                    purchase.Discount))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<DashboardPurchaseItemRow>> GetReceivedItemsAsync(
        DateOnly fromDate, DateOnly toDate, CancellationToken ct = default) =>
        await (
                from item in context.PurchaseItems.AsNoTracking()
                join purchase in context.Purchases.AsNoTracking() on item.PurchaseId equals purchase.Id
                where purchase.Status == PurchaseStatus.Received
                      && purchase.PurchaseDate >= fromDate
                      && purchase.PurchaseDate < toDate
                select new DashboardPurchaseItemRow(
                    item.PurchaseId,
                    item.ProductId,
                    item.ProductName,
                    item.Quantity,
                    item.UnitCost,
                    item.LandedUnitCost))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<DashboardStockValueRow>> GetStockOnHandAsync(CancellationToken ct = default) =>
        await (
                from product in context.Products.AsNoTracking()
                where product.StockTrack && product.Type == ItemType.Product
                let stock = context.ProductVariants
                    .Where(v => v.ProductId == product.Id && v.StockQuantity > 0)
                    .Sum(v => v.StockQuantity) ?? 0m
                where stock > 0
                select new DashboardStockValueRow(product.Id, stock, product.BaseCostPrice))
            .ToListAsync(ct);
}
