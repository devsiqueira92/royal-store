using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Fiscal.IbsCbs;

/// <param name="Date">Day to look at; null is today.</param>
public sealed record GetIbsCbsCstsQuery(DateOnly? Date = null) : IRequest<Result<IReadOnlyList<IbsCbsCstResponse>>>;

/// <param name="CstCode">Only the classifications of this CST.</param>
/// <param name="Date">Day to look at; null is today.</param>
public sealed record GetIbsCbsClassificationsQuery(string? CstCode = null, DateOnly? Date = null)
    : IRequest<Result<IReadOnlyList<IbsCbsClassificationResponse>>>;

public sealed class IbsCbsTableQueriesHandler(IIbsCbsRepository repository, TimeProvider timeProvider)
    : IRequestHandler<GetIbsCbsCstsQuery, Result<IReadOnlyList<IbsCbsCstResponse>>>,
        IRequestHandler<GetIbsCbsClassificationsQuery, Result<IReadOnlyList<IbsCbsClassificationResponse>>>
{
    public async Task<Result<IReadOnlyList<IbsCbsCstResponse>>> Handle(
        GetIbsCbsCstsQuery query, CancellationToken cancellationToken)
    {
        var csts = await repository.GetCstsAsync(DayOf(query.Date), cancellationToken);
        return Result<IReadOnlyList<IbsCbsCstResponse>>.Success([.. csts.Select(IbsCbsCstResponse.From)]);
    }

    public async Task<Result<IReadOnlyList<IbsCbsClassificationResponse>>> Handle(
        GetIbsCbsClassificationsQuery query, CancellationToken cancellationToken)
    {
        var rows = await repository.GetClassificationsAsync(DayOf(query.Date), query.CstCode, cancellationToken);
        return Result<IReadOnlyList<IbsCbsClassificationResponse>>.Success(
            [.. rows.Select(IbsCbsClassificationResponse.From)]);
    }

    private DateOnly DayOf(DateOnly? date) => date ?? FiscalDay.Of(timeProvider.GetUtcNow());
}
