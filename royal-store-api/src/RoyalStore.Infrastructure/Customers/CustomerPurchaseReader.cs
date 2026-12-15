using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Customers.DTOs;
using RoyalStore.Domain.Payments;
using RoyalStore.Infrastructure.Persistence;

namespace RoyalStore.Infrastructure.Customers;

/// <summary>
/// Tenant scoping comes from the context's global query filters (Customers, Sales, SaleItems, SalePayments,
/// Payments). At most two round trips: the totals (which also prove the customer is in the tenant), then the
/// latest sales, skipped when there are none.
/// </summary>
public sealed class CustomerPurchaseReader(RoyalStoreContext context) : ICustomerPurchaseReader
{
    public async Task<CustomerPurchaseData?> GetAsync(
        Guid customerId, DateTime windowStart, int take, CancellationToken ct = default)
    {
        // One SQL statement: each aggregate is a correlated subquery of the customer row.
        var row = await context.Customers
            .AsNoTracking()
            .Where(c => c.Id == customerId)
            .Select(c => new
            {
                PurchaseCount = context.Sales.Count(s => s.CustomerId == c.Id),
                TotalSpent = context.Sales.Where(s => s.CustomerId == c.Id).Sum(s => (decimal?)s.TotalAmount),
                FirstPurchaseAt = context.Sales.Where(s => s.CustomerId == c.Id).Min(s => (DateTime?)s.SoldAt),
                LastPurchaseAt = context.Sales.Where(s => s.CustomerId == c.Id).Max(s => (DateTime?)s.SoldAt),
                PurchasesInWindow = context.Sales.Count(s => s.CustomerId == c.Id && s.SoldAt >= windowStart),
                SpentInWindow = context.Sales
                    .Where(s => s.CustomerId == c.Id && s.SoldAt >= windowStart)
                    .Sum(s => (decimal?)s.TotalAmount),
                StoreSpentInWindow = context.Sales
                    .Where(s => s.CustomerId != null && s.SoldAt >= windowStart)
                    .Sum(s => (decimal?)s.TotalAmount),
                StoreBuyersInWindow = context.Sales
                    .Where(s => s.CustomerId != null && s.SoldAt >= windowStart)
                    .Select(s => s.CustomerId)
                    .Distinct()
                    .Count(),
            })
            .FirstOrDefaultAsync(ct);

        if (row is null)
            return null;

        var totals = new CustomerPurchaseTotals(
            row.PurchaseCount,
            row.TotalSpent ?? 0m,
            row.FirstPurchaseAt,
            row.LastPurchaseAt,
            row.PurchasesInWindow,
            row.SpentInWindow ?? 0m,
            row.StoreBuyersInWindow == 0 ? 0m : (row.StoreSpentInWindow ?? 0m) / row.StoreBuyersInWindow);

        if (row.PurchaseCount == 0 || take == 0)
            return new CustomerPurchaseData(totals, []);

        var recent = await context.Sales
            .AsNoTracking()
            .Where(s => s.CustomerId == customerId)
            .OrderByDescending(s => s.SoldAt)
            .ThenByDescending(s => s.Id)
            .Take(take)
            .Select(s => new CustomerPurchaseResponse(
                s.Id,
                s.SoldAt,
                s.TotalAmount,
                s.Items
                    .Select(i => new CustomerPurchaseItemResponse(i.ProductName, i.Quantity, i.TotalPrice))
                    .ToList(),
                (from payment in s.Payments
                 join method in context.Payments on payment.PaymentId equals method.Id into methods
                 from method in methods.DefaultIfEmpty()
                 select new CustomerPurchasePaymentResponse(
                     method == null ? null : method.Name,
                     method == null ? null : (PaymentMethodType?)method.PaymentMethod,
                     payment.Amount))
                    .ToList()))
            .ToListAsync(ct);

        return new CustomerPurchaseData(totals, recent);
    }

    public async Task<LapsedCustomers> GetLapsedAsync(
        DateTime windowStart, DateTime lastPurchaseBefore, CancellationToken ct = default)
    {
        // Per-customer totals in the window, kept only when the last sale is old enough, then joined to active customers.
        var lapsed = context.Sales
            .AsNoTracking()
            .Where(s => s.CustomerId != null && s.SoldAt >= windowStart)
            .GroupBy(s => s.CustomerId!.Value)
            .Select(g => new
            {
                CustomerId = g.Key,
                LastPurchaseAt = g.Max(s => s.SoldAt),
                Purchases = g.Count(),
                Spent = g.Sum(s => s.TotalAmount),
            })
            .Where(x => x.LastPurchaseAt < lastPurchaseBefore);

        var customers = await (
                from row in lapsed
                join customer in context.Customers.AsNoTracking() on row.CustomerId equals customer.Id
                where customer.IsActive
                select new LapsedCustomerRow(customer.Id, customer.Name, row.LastPurchaseAt, row.Purchases, row.Spent))
            .ToListAsync(ct);

        if (customers.Count == 0)
            return new LapsedCustomers(0m, customers);

        var store = await context.Sales
            .AsNoTracking()
            .Where(s => s.CustomerId != null && s.SoldAt >= windowStart)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Spent = g.Sum(s => s.TotalAmount),
                Buyers = g.Select(s => s.CustomerId).Distinct().Count(),
            })
            .FirstOrDefaultAsync(ct);

        var average = store is null || store.Buyers == 0 ? 0m : store.Spent / store.Buyers;
        return new LapsedCustomers(average, customers);
    }
}
