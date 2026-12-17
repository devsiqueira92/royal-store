using MediatR;
using RoyalStore.Application.Receivables.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Receivables.Queries.GetReceivables;

public sealed record GetReceivablesQuery(
    ReceivableFilter Filter = ReceivableFilter.Open,
    DateOnly? DueFrom = null,
    DateOnly? DueTo = null,
    string? Search = null,
    int Page = 1,
    int PageSize = GetReceivablesQuery.DefaultPageSize) : IRequest<Result<ReceivablePageResponse>>
{
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 200;
}
