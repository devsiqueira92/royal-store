using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Sales.DTOs;
using RoyalStore.Application.Sales.Queries.GetSalesList;
using RoyalStore.Domain.Payments;
using RoyalStore.Domain.Sales;
using RoyalStore.Infrastructure.Persistence;

namespace RoyalStore.Infrastructure.Persistence.Repositories;

public sealed class SaleRepository : ISaleRepository
{
    private readonly RoyalStoreContext _context;

    private static readonly string CashCode = ((int)FiscalPaymentType.Cash).ToString("D2");
    private static readonly string CreditCode = ((int)FiscalPaymentType.CreditCard).ToString("D2");
    private static readonly string DebitCode = ((int)FiscalPaymentType.DebitCard).ToString("D2");

    public SaleRepository(RoyalStoreContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Sale sale, CancellationToken ct = default) =>
        await _context.Sales.AddAsync(sale, ct);

    public async Task AddItemsAsync(IEnumerable<SaleItem> items, CancellationToken ct = default) =>
        await _context.SaleItems.AddRangeAsync(items, ct);

    public async Task AddPaymentsAsync(IEnumerable<SalePayment> payments, CancellationToken ct = default) =>
        await _context.SalePayments.AddRangeAsync(payments, ct);

    public async Task<HashSet<Guid>> GetExistingIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default) =>
        new HashSet<Guid>(await _context.Sales
            .Where(s => ids.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync(ct));

    public async Task<Sale?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _context.Sales.FindAsync([id], ct);

    public async Task<Sale?> GetForInvoicingAsync(Guid id, CancellationToken ct = default) =>
        await _context.Sales
            .Include(s => s.Items)
            .Include(s => s.Payments)
            .FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task<IReadOnlyList<Guid>> GetPendingInvoiceIdsAsync(DateTime soldAfter, DateTime soldBefore, int take,
        CancellationToken ct = default) =>
        await _context.Sales
            .AsNoTracking()
            .Where(s => s.FiscalStatus == InvoiceStatus.Pending && s.SoldAt >= soldAfter && s.SoldAt <= soldBefore)
            .OrderBy(s => s.SoldAt)
            .Select(s => s.Id)
            .Take(take)
            .ToListAsync(ct);

    // Include the aggregate's collection rather than Select-project it, then resolve the display name
    // with a second scalar query (058 research Decision 1/2) — the Select-projection shape broke three
    // times at runtime in feature 057's list endpoint.
    public async Task<SaleWithSellerName?> GetDetailsByIdAsync(Guid id, CancellationToken ct = default)
    {
        var sale = await _context.Sales
            .AsNoTracking()
            .Include(s => s.Items)
            .Include(s => s.Payments)
            .ThenInclude(p => p.Fees)
            .Include(s => s.Payments)
            .ThenInclude(p => p.Receivables)
            .AsSplitQuery()
            .FirstOrDefaultAsync(s => s.Id == id, ct);
        if (sale is null)
            return null;

        var paymentIds = sale.Payments.Select(p => p.PaymentId).Distinct().ToList();
        var methodById = await _context.Payments
            .AsNoTracking()
            .Where(p => paymentIds.Contains(p.Id))
            .Select(p => new { p.Id, p.Name, p.PaymentMethod })
            .ToDictionaryAsync(p => p.Id, ct);
        // Always found: a payment line requires its method, and methods are never deleted.
        var payments = sale.Payments
            .OrderByDescending(p => p.Amount)
            .Select(p => new SalePaymentDetailsResponse(
                methodById[p.PaymentId].Name,
                methodById[p.PaymentId].PaymentMethod,
                p.Card.Flag,
                p.Card.Installments ?? 1,
                p.Amount,
                [.. p.Receivables.OrderBy(r => r.Installment).Select(SaleReceivableResponse.From)]))
            .ToList();

        var sellerName = sale.UserId is null
            ? null
            : await _context.Profiles
                  .Where(p => p.UserId == sale.UserId)
                  .Select(p => p.FullName)
                  .FirstOrDefaultAsync(ct)
              ?? await _context.Users
                  .Where(u => u.Id == sale.UserId)
                  .Select(u => u.UserName)
                  .FirstOrDefaultAsync(ct);

        return new SaleWithSellerName(sale, sellerName, payments);
    }

    // Same Include-the-aggregate shape as GetDetailsByIdAsync (059 research Decision 1), extended with
    // two follow-up lookups: the tenant's own store name, and a batched dictionary of every distinct
    // payment method name referenced by the sale's payments — one query regardless of split-tender size
    // (059 research Decisions 2/3), rather than a correlated subquery per payment line. The raw
    // SaleItem/SalePayment entities are resolved into ReceiptItemResponse/ReceiptPaymentResponse DTOs
    // right here, in Infrastructure, so no Domain entity crosses back into the Application layer's
    // response-shaping code.
    public async Task<SaleReceiptData?> GetReceiptByIdAsync(Guid id, CancellationToken ct = default)
    {
        var sale = await _context.Sales
            .AsNoTracking()
            .Include(s => s.Items)
            .Include(s => s.Payments)
            .FirstOrDefaultAsync(s => s.Id == id, ct);
        if (sale is null)
            return null;

        var storeName = await _context.Tenants
            .Where(t => t.Id == sale.TenantId)
            .Select(t => t.StoreName)
            .FirstOrDefaultAsync(ct);

        var items = sale.Items
            .Select(i =>
            {
                var rates = i.TaxRates;
                var taxPercentage = (rates.NationalRate ?? 0) + (rates.FederalRate ?? 0)
                    + (rates.ImportedFederalRate ?? 0) + (rates.StateRate ?? 0) + (rates.MunicipalRate ?? 0);

                return new ReceiptItemResponse(i.ProductName, i.Quantity, i.UnitPrice, i.TotalPrice, i.Catalog.Sku,
                    taxPercentage, i.TotalPrice * taxPercentage / 100m);
            })
            .ToList();

        var paymentIds = sale.Payments.Select(p => p.PaymentId).Distinct().ToList();
        var paymentMethods = await _context.Payments
            .AsNoTracking()
            .Where(p => paymentIds.Contains(p.Id))
            .Select(p => new { p.Id, p.PaymentMethod })
            .ToDictionaryAsync(x => x.Id, x => x.PaymentMethod, ct);

        var payments = sale.Payments
            .Select(p => new ReceiptPaymentResponse(
                paymentMethods.TryGetValue(p.PaymentId, out var method) ? method : null, p.Amount))
            .ToList();

        // Sale.DiscountAmount only holds the manual, cashier-entered discount — the receipt's
        // total needs every discount actually applied, so loyalty and payment-method discounts
        // are folded in here (cashback is settlement, not a discount, so it stays out).
        var totalDiscount = sale.DiscountAmount + sale.LoyaltyDiscountApplied + sale.PaymentDiscountApplied;

        return new SaleReceiptData(sale, storeName, totalDiscount, items, payments);
    }

    public Task UpdateAsync(Sale sale, CancellationToken ct = default)
    {
        _context.Sales.Update(sale);
        return Task.CompletedTask;
    }

    public async Task<ShiftSalesTotals> GetShiftSalesTotalsAsync(Guid cashShiftId, CancellationToken ct = default)
    {
        // Sum and count in one round trip; no row at all when the shift has no sales.
        var salesAggregate = await _context.Sales
            .AsNoTracking()
            .Where(s => s.CashShiftId == cashShiftId)
            .GroupBy(_ => 1)
            .Select(g => new { Total = g.Sum(s => s.TotalAmount), Count = g.Count() })
            .FirstOrDefaultAsync(ct);

        // Classified by the catalog Payment's fiscal code, not SalePayment.Card.Type — that owned
        // column is also named "PaymentType" in the database but holds "credit"/"debit" card detail
        // (039-cash-shift-summary research.md Decision 1).
        var byCode = await (
                from payment in _context.SalePayments.AsNoTracking()
                join sale in _context.Sales.AsNoTracking() on payment.SaleId equals sale.Id
                join method in _context.Payments.AsNoTracking() on payment.PaymentId equals method.Id
                where sale.CashShiftId == cashShiftId
                    && (method.PaymentType == CashCode
                        || method.PaymentType == CreditCode
                        || method.PaymentType == DebitCode)
                group payment by method.PaymentType into g
                select new { Code = g.Key, Total = g.Sum(p => p.Amount) })
            .ToDictionaryAsync(x => x.Code, x => x.Total, ct);

        return new ShiftSalesTotals(
            salesAggregate?.Total ?? 0m,
            byCode.GetValueOrDefault(CashCode),
            byCode.GetValueOrDefault(CreditCode),
            byCode.GetValueOrDefault(DebitCode),
            salesAggregate?.Count ?? 0);
    }

    public async Task<IReadOnlyDictionary<Guid, ShiftSalesTotals>> GetSalesTotalsByShiftAsync(CancellationToken ct = default)
    {
        // Tenant-wide counterpart of GetShiftSalesTotalsAsync for the shift list: same two aggregates,
        // grouped by shift instead of filtered to one, so the list costs two queries for any shift count.
        var salesByShift = await _context.Sales
            .AsNoTracking()
            .Where(s => s.CashShiftId != null)
            .GroupBy(s => s.CashShiftId!.Value)
            .Select(g => new { ShiftId = g.Key, Total = g.Sum(s => s.TotalAmount), Count = g.Count() })
            .ToListAsync(ct);

        var byShiftAndCode = await (
                from payment in _context.SalePayments.AsNoTracking()
                join sale in _context.Sales.AsNoTracking() on payment.SaleId equals sale.Id
                join method in _context.Payments.AsNoTracking() on payment.PaymentId equals method.Id
                where sale.CashShiftId != null
                    && (method.PaymentType == CashCode
                        || method.PaymentType == CreditCode
                        || method.PaymentType == DebitCode)
                group payment by new { ShiftId = sale.CashShiftId!.Value, Code = method.PaymentType } into g
                select new { g.Key.ShiftId, g.Key.Code, Total = g.Sum(p => p.Amount) })
            .ToListAsync(ct);

        var paymentTotals = byShiftAndCode.ToDictionary(x => (x.ShiftId, x.Code), x => x.Total);
        decimal PaymentTotal(Guid shiftId, string code) => paymentTotals.GetValueOrDefault((shiftId, code));

        return salesByShift.ToDictionary(
            s => s.ShiftId,
            s => new ShiftSalesTotals(
                s.Total,
                PaymentTotal(s.ShiftId, CashCode),
                PaymentTotal(s.ShiftId, CreditCode),
                PaymentTotal(s.ShiftId, DebitCode),
                s.Count));
    }

    // Seller name resolved with the same profile-first, login-name-fallback rule
    // CashShiftRepository.GetAllWithMovementTotalsAsync already uses for "which store user did this" —
    // both lookups are already-null-safe against a null UserId (057 research Decision 2).
    public async Task<IReadOnlyList<SaleWithNamesProjection>> GetPageAsync(
        SalesListFilter filter,
        SalesListCursor? after,
        int take,
        CancellationToken ct = default)
    {
        var (normalizedSellerName, normalizedCustomerName, soldFrom, soldTo, fulfillmentMode) = filter;
        var query = _context.Sales.AsNoTracking().AsQueryable();

        // Keyset: strictly after the last sale delivered, as a row-value comparison
        // ("SoldAt", "Id") < (@soldAt, @id) — matches the ORDER BY below and the
        // (TenantId, SoldAt, Id) index, so every page costs the same (067 FR-007, SC-002).
        if (after is not null)
        {
            var afterSoldAt = DateTime.SpecifyKind(after.SoldAt, DateTimeKind.Utc);
            var afterId = after.Id;
            query = query.Where(s => EF.Functions.LessThan(
                ValueTuple.Create(s.SoldAt, s.Id), ValueTuple.Create(afterSoldAt, afterId)));
        }

        // Day-range bounds on SoldAt, inclusive on both ends (057 research Decision 4). SoldAt is
        // stored as "timestamp with time zone"; Npgsql requires Kind=Utc, never Unspecified (the
        // Kind DateOnly.ToDateTime produces by default).
        if (soldFrom.HasValue)
        {
            var from = DateTime.SpecifyKind(soldFrom.Value.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            query = query.Where(s => s.SoldAt >= from);
        }

        if (soldTo.HasValue)
        {
            var to = DateTime.SpecifyKind(soldTo.Value.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            query = query.Where(s => s.SoldAt < to);
        }

        if (fulfillmentMode.HasValue)
            query = query.Where(s => s.FulfillmentMode == fulfillmentMode.Value);

        // Accent-/case-insensitive match via the existing fn_normalize_search_text function, mapped
        // as a DbFunction rather than a new computed column (057 research Decision 3).
        if (!string.IsNullOrEmpty(normalizedCustomerName))
            query = query.Where(s => s.CustomerSnapshot != null
                && RoyalStoreContext.NormalizeSearchText(s.CustomerSnapshot.Name).Contains(normalizedCustomerName));

        // Filtered directly against Sale (the same correlated sub-select used again in the final
        // Select below) rather than against the projected SaleWithNamesProjection record: EF cannot
        // translate a Where that reads SellerName back off a freshly constructed record — it throws
        // "could not be translated" at runtime despite compiling, because the record's SellerName
        // field is itself a correlated sub-select, not a plain column.
        if (!string.IsNullOrEmpty(normalizedSellerName))
            query = query.Where(s => RoyalStoreContext.NormalizeSearchText(
                    _context.Profiles.Where(p => p.UserId == s.UserId).Select(p => p.FullName).FirstOrDefault()
                        ?? _context.Users.Where(u => u.Id == s.UserId).Select(u => u.UserName).FirstOrDefault())
                .Contains(normalizedSellerName));

        // Order on the entity's own column before projecting — Select/Where preserve ordering, but
        // EF cannot translate OrderByDescending(p => p.SoldAt) once SoldAt is read back off a freshly
        // constructed SaleWithNamesProjection, same issue as the seller-name filter above.
        return await query
            .OrderByDescending(s => s.SoldAt)
            .ThenByDescending(s => s.Id)
            .Take(take)
            .Select(s => new SaleWithNamesProjection(
                s.Id,
                _context.Profiles.Where(p => p.UserId == s.UserId).Select(p => p.FullName).FirstOrDefault()
                    ?? _context.Users.Where(u => u.Id == s.UserId).Select(u => u.UserName).FirstOrDefault(),
                s.Subtotal,
                // Every discount given, as on the receipt: the list's subtotal less this is what was owed.
                s.DiscountAmount + s.LoyaltyDiscountApplied + s.PaymentDiscountApplied,
                s.TotalAmount,
                s.EstimatedNetAmount,
                s.CustomerSnapshot != null ? s.CustomerSnapshot.Name : null,
                s.SoldAt,
                s.FulfillmentMode))
            .ToListAsync(ct);
    }
}
