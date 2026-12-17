using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Fiscal;
using RoyalStore.Application.Receivables.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Application.Receivables.Queries.GetReceivables;

/// <summary>
/// The accounts receivable. Overdue days and late charges depend on today, so they are worked out here
/// rather than stored; the charges come from the methods' current late fees.
/// </summary>
public sealed class GetReceivablesQueryHandler(
    IReceivableRepository receivableRepository,
    IPaymentRepository paymentRepository,
    TimeProvider timeProvider)
    : IRequestHandler<GetReceivablesQuery, Result<ReceivablePageResponse>>
{
    public async Task<Result<ReceivablePageResponse>> Handle(
        GetReceivablesQuery query, CancellationToken cancellationToken)
    {
        var today = FiscalDay.Of(timeProvider.GetUtcNow());

        var (rows, totalCount) = await receivableRepository.GetPageAsync(
            new ReceivableQuery(query.Filter, query.DueFrom, query.DueTo, query.Search?.Trim(), query.Page,
                query.PageSize),
            today, cancellationToken);

        var summary = await receivableRepository.GetSummaryAsync(today, cancellationToken);

        // The late fees of the methods of the overdue installments, in one query.
        var overdueMethodIds = rows.Where(r => IsOverdue(r, today)).Select(r => r.PaymentId).Distinct().ToList();
        var methods = overdueMethodIds.Count > 0
            ? (await paymentRepository.GetByIdsAsync(overdueMethodIds, cancellationToken)).ToDictionary(m => m.Id)
            : [];

        var items = rows
            .Select(row =>
            {
                var daysOverdue = IsOverdue(row, today) ? today.DayNumber - row.DueDate.DayNumber : 0;
                var lateCharge = daysOverdue > 0 && methods.TryGetValue(row.PaymentId, out var method)
                    ? method.LateChargeOn(row.Amount, row.InstallmentCount, daysOverdue)
                    : 0m;
                return ReceivableResponse.From(row, daysOverdue, lateCharge);
            })
            .ToList();

        return new ReceivablePageResponse(items, totalCount, query.Page, query.PageSize, summary);
    }

    private static bool IsOverdue(ReceivableRow row, DateOnly today) =>
        row.Status == ReceivableStatus.Pending && row.DueDate < today;
}
