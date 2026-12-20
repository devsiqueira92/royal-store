using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Purchases.Queries.GetPurchases;
using RoyalStore.Domain.Purchases;

namespace RoyalStore.Infrastructure.Persistence.Repositories;

public sealed class PurchaseRepository(RoyalStoreContext context) : IPurchaseRepository
{
    public async Task AddAsync(Purchase purchase, CancellationToken ct = default) =>
        await context.Purchases.AddAsync(purchase, ct);

    public async Task AddItemAsync(PurchaseItem item, CancellationToken ct = default) =>
        await context.PurchaseItems.AddAsync(item, ct);

    public void RemoveItem(PurchaseItem item) => context.PurchaseItems.Remove(item);

    public async Task<Purchase?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await context.Purchases
            .Include(p => p.Items)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<int> GetNextNumberAsync(CancellationToken ct = default) =>
        (await context.Purchases.MaxAsync(p => (int?)p.Number, ct) ?? 0) + 1;

    public async Task<IReadOnlyList<PurchaseListRow>> GetPageAsync(
        PurchasesListFilter filter, PurchasesCursor? after, int take, CancellationToken ct = default)
    {
        var query = context.Purchases.AsNoTracking();

        if (filter.Status is { } status)
            query = query.Where(p => p.Status == status);

        if (filter.SupplierId is { } supplierId)
            query = query.Where(p => p.SupplierId == supplierId);

        if (filter.From is { } from)
            query = query.Where(p => p.PurchaseDate >= from);

        if (filter.To is { } to)
            query = query.Where(p => p.PurchaseDate <= to);

        if (after is not null)
        {
            var afterDate = after.PurchaseDate;
            var afterNumber = after.Number;
            query = query.Where(p => EF.Functions.LessThan(
                ValueTuple.Create(p.PurchaseDate, p.Number), ValueTuple.Create(afterDate, afterNumber)));
        }

        // The total is computed in SQL as the aggregate does it: each line rounded to cents, plus freight,
        // less discount (PostgreSQL rounds numeric half away from zero, as Math.Round does here).
        return await (
                from p in query
                join s in context.Suppliers on p.SupplierId equals (Guid?)s.Id into suppliers
                from s in suppliers.DefaultIfEmpty()
                orderby p.PurchaseDate descending, p.Number descending
                select new PurchaseListRow(
                    p.Id, p.Number, p.PurchaseDate, p.SupplierId, s != null ? s.Name : null, p.InvoiceNumber,
                    p.Status, p.Items.Count(),
                    p.Items.Sum(i => Math.Round(i.Quantity * i.UnitCost, 2)) + p.Freight - p.Discount,
                    p.ReceivedAt))
            .Take(take)
            .ToListAsync(ct);
    }

    public void Remove(Purchase purchase) => context.Purchases.Remove(purchase);
}
