using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Receivables;
using RoyalStore.Application.Receivables.DTOs;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Infrastructure.Persistence.Repositories;

public sealed class ReceivableRepository(RoyalStoreContext context) : IReceivableRepository
{
    public async Task<SalePaymentReceivable?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await context.SalePaymentReceivables.FirstOrDefaultAsync(r => r.Id == id, ct);

    /// <summary>One joined query: the installment, its payment line, the sale and the method.</summary>
    public async Task<(IReadOnlyList<ReceivableRow> Rows, int TotalCount)> GetPageAsync(
        ReceivableQuery query, DateOnly today, CancellationToken ct = default)
    {
        var rows =
            from r in Filtered(query, today)
            join sp in context.SalePayments on r.SalePaymentId equals sp.Id
            join s in context.Sales on sp.SaleId equals s.Id
            join m in context.Payments on sp.PaymentId equals m.Id
            join a in context.FinancialAccounts on r.FinancialAccountId equals a.Id into accounts
            from a in accounts.DefaultIfEmpty()
            select new { r, sp, s, m, AccountName = a == null ? null : a.Name };

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{EscapeLike(query.Search)}%";
            rows = rows.Where(x => EF.Functions.ILike(x.m.Name, pattern, "\\")
                                   || (x.s.CustomerSnapshot != null
                                       && EF.Functions.ILike(x.s.CustomerSnapshot.Name, pattern, "\\")));
        }

        var totalCount = await rows.CountAsync(ct);

        // Received: the latest receipt first. Otherwise what falls due first, the received ones last.
        var ordered = query.Filter == ReceivableFilter.Received
            ? rows.OrderByDescending(x => x.r.ReceivedOn).ThenBy(x => x.r.DueDate)
            : rows.OrderBy(x => x.r.Status == ReceivableStatus.Received).ThenBy(x => x.r.DueDate);

        var page = await ordered
            // Installments of one payment stay together, in order.
            .ThenBy(x => x.r.SalePaymentId)
            .ThenBy(x => x.r.Installment)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(x => new ReceivableRow(
                x.r.Id,
                x.s.Id,
                x.s.SoldAt,
                x.s.CustomerSnapshot == null ? null : x.s.CustomerSnapshot.Name,
                x.m.Id,
                x.m.Name,
                x.m.PaymentMethod,
                x.r.Installment,
                x.sp.Card.Installments ?? 1,
                x.r.DueDate,
                x.r.Amount,
                x.r.FeeAmount,
                x.r.Status,
                x.r.ReceivedOn,
                x.r.ReceivedAmount,
                x.AccountName,
                x.r.Notes))
            .AsNoTracking()
            .ToListAsync(ct);

        return (page, totalCount);
    }

    public async Task<ReceivableSummaryResponse> GetSummaryAsync(DateOnly today, CancellationToken ct = default)
    {
        var monthStart = new DateOnly(today.Year, today.Month, 1);

        var summary = await context.SalePaymentReceivables
            .AsNoTracking()
            .GroupBy(_ => 1)
            .Select(g => new ReceivableSummaryResponse(
                g.Sum(r => r.Status == ReceivableStatus.Pending && r.DueDate < today ? r.Amount : 0m),
                g.Sum(r => r.Status == ReceivableStatus.Pending && r.DueDate < today ? 1 : 0),
                g.Sum(r => r.Status == ReceivableStatus.Pending && r.DueDate >= today ? r.Amount : 0m),
                g.Sum(r => r.Status == ReceivableStatus.Pending && r.DueDate >= today ? 1 : 0),
                g.Sum(r => r.Status == ReceivableStatus.Scheduled ? r.Amount - r.FeeAmount : 0m),
                g.Sum(r => r.Status == ReceivableStatus.Scheduled ? 1 : 0),
                g.Sum(r => r.Status == ReceivableStatus.Received && r.ReceivedOn >= monthStart
                    ? r.ReceivedAmount ?? 0m
                    : 0m),
                g.Sum(r => r.Status == ReceivableStatus.Received && r.ReceivedOn >= monthStart ? 1 : 0)))
            .FirstOrDefaultAsync(ct);

        return summary ?? ReceivableSummaryResponse.Empty;
    }

    private IQueryable<SalePaymentReceivable> Filtered(ReceivableQuery query, DateOnly today)
    {
        var receivables = context.SalePaymentReceivables.AsNoTracking();

        receivables = query.Filter switch
        {
            ReceivableFilter.Open => receivables.Where(r => r.Status != ReceivableStatus.Received),
            ReceivableFilter.Overdue => receivables.Where(r => r.Status == ReceivableStatus.Pending && r.DueDate < today),
            ReceivableFilter.Pending => receivables.Where(r => r.Status == ReceivableStatus.Pending),
            ReceivableFilter.Scheduled => receivables.Where(r => r.Status == ReceivableStatus.Scheduled),
            ReceivableFilter.Received => receivables.Where(r => r.Status == ReceivableStatus.Received),
            _ => receivables,
        };

        if (query.DueFrom is { } from)
            receivables = receivables.Where(r => r.DueDate >= from);

        if (query.DueTo is { } to)
            receivables = receivables.Where(r => r.DueDate <= to);

        return receivables;
    }

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
