using RoyalStore.Application.Receivables;
using RoyalStore.Application.Receivables.DTOs;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Application.Abstractions.Data;

/// <summary>The installments of sales still to be received, and those already received.</summary>
public interface IReceivableRepository
{
    /// <summary>Tracked, for a receipt or a reversal.</summary>
    Task<SalePaymentReceivable?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>One page of installments, with the sale and the method each came from.</summary>
    Task<(IReadOnlyList<ReceivableRow> Rows, int TotalCount)> GetPageAsync(
        ReceivableQuery query, DateOnly today, CancellationToken ct = default);

    /// <summary>What is open, overdue and received, over every installment of the store.</summary>
    Task<ReceivableSummaryResponse> GetSummaryAsync(DateOnly today, CancellationToken ct = default);
}

/// <param name="DueFrom">Inclusive; null has no lower bound.</param>
/// <param name="DueTo">Inclusive; null has no upper bound.</param>
/// <param name="Search">Part of the customer's or the method's name, any case.</param>
public sealed record ReceivableQuery(
    ReceivableFilter Filter, DateOnly? DueFrom, DateOnly? DueTo, string? Search, int Page, int PageSize);
