using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Infrastructure.Persistence;

namespace RoyalStore.Infrastructure.Dashboard;

/// <summary>
/// Narrow, untracked projections for the sales dashboard. Tenant scoping comes from the context's
/// global query filters; the <c>(TenantId, SoldAt, Id)</c> sales index serves every date window.
/// </summary>
public sealed class SalesDashboardReader(RoyalStoreContext context) : ISalesDashboardReader
{
    public async Task<IReadOnlyList<DashboardSaleRow>> GetSalesAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
        await context.Sales
            .AsNoTracking()
            .Where(s => s.SoldAt >= fromUtc && s.SoldAt < toUtc)
            .Select(s => new DashboardSaleRow(
                s.Id,
                s.SoldAt,
                s.TotalAmount,
                s.EstimatedNetAmount ?? s.TotalAmount,
                s.PaymentSurcharge,
                s.DiscountAmount + s.LoyaltyDiscountApplied + s.PaymentDiscountApplied,
                s.CustomerId))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<DashboardItemRow>> GetItemsAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
        await (
                from item in context.SaleItems.AsNoTracking()
                join sale in context.Sales.AsNoTracking() on item.SaleId equals sale.Id
                join product in context.Products.AsNoTracking() on item.ProductId equals product.Id into products
                from product in products.DefaultIfEmpty()
                where sale.SoldAt >= fromUtc && sale.SoldAt < toUtc
                select new DashboardItemRow(
                    item.SaleId,
                    item.ProductId,
                    item.ProductName,
                    // The live category while the product exists; once deleted, the one snapshotted at sale time.
                    product == null ? item.CategoryId : product.CategoryId,
                    item.Quantity,
                    item.TotalPrice,
                    item.CostPrice))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<DashboardPaymentRow>> GetPaymentsAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
        await (
                from payment in context.SalePayments.AsNoTracking()
                join sale in context.Sales.AsNoTracking() on payment.SaleId equals sale.Id
                join method in context.Payments.AsNoTracking() on payment.PaymentId equals method.Id
                where sale.SoldAt >= fromUtc && sale.SoldAt < toUtc
                select new DashboardPaymentRow(
                    payment.SaleId,
                    payment.PaymentId,
                    method.PaymentMethod,
                    method.PaymentType,
                    payment.Amount))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<DashboardCategoryRow>> GetCategoriesAsync(CancellationToken ct = default) =>
        await context.Categories
            .AsNoTracking()
            .Select(c => new DashboardCategoryRow(c.Id, c.Name, c.Color))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<DashboardStockAlertRow>> GetStockAlertsAsync(int take, CancellationToken ct = default)
    {
        var rows = await (
                from variant in context.ProductVariants.AsNoTracking()
                join product in context.Products.AsNoTracking() on variant.ProductId equals product.Id
                where product.IsActive
                      && product.StockTrack
                      && variant.StockQuantity != null
                      && variant.MinStockQuantity != null
                      && variant.StockQuantity <= variant.MinStockQuantity
                orderby variant.StockQuantity, product.Name
                select new
                {
                    variant.Id,
                    variant.ProductId,
                    product.Name,
                    variant.OptionName,
                    variant.Size,
                    variant.Color,
                    Quantity = variant.StockQuantity!.Value,
                    Min = variant.MinStockQuantity!.Value,
                })
            .Take(take)
            .ToListAsync(ct);

        return
        [
            .. rows.Select(r => new DashboardStockAlertRow(
                r.Id,
                r.ProductId,
                r.Name,
                string.Join(" · ", new[] { r.OptionName, r.Size, r.Color }.Where(p => !string.IsNullOrWhiteSpace(p))),
                r.Quantity,
                r.Min)),
        ];
    }

    public async Task<IReadOnlyList<DashboardStagnantProductRow>> GetStagnantProductsAsync(
        DateTime sinceUtc, CancellationToken ct = default)
    {
        var since = new DateTimeOffset(DateTime.SpecifyKind(sinceUtc, DateTimeKind.Utc));

        // Correlated subqueries: stock on hand and the last sale per product, filtered in the database.
        var rows = await (
                from product in context.Products.AsNoTracking()
                where product.IsActive && product.StockTrack && product.CreatedAt < since
                let stock = context.ProductVariants
                    .Where(v => v.ProductId == product.Id && v.StockQuantity > 0)
                    .Sum(v => v.StockQuantity) ?? 0m
                let lastSoldAt = (
                    from item in context.SaleItems
                    join sale in context.Sales on item.SaleId equals sale.Id
                    where item.ProductId == product.Id
                    select (DateTime?)sale.SoldAt).Max()
                where stock > 0 && (lastSoldAt == null || lastSoldAt < sinceUtc)
                select new DashboardStagnantProductRow(
                    product.Id,
                    product.Name,
                    stock,
                    product.BaseCostPrice,
                    lastSoldAt,
                    product.CreatedAt))
            .ToListAsync(ct);

        return rows;
    }
}
