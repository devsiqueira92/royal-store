using MediatR;
using RoyalStore.Application.Dashboard.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Dashboard.Queries.GetSalesDashboard;

/// <summary>
/// Sales results of <paramref name="Month"/> (default: the current month) against
/// <paramref name="CompareMonth"/> (default: the month before <paramref name="Month"/>). Months are
/// calendar months in <paramref name="TimeZone"/> (IANA id; default <c>America/Sao_Paulo</c>), so a
/// sale at 22:00 local on the 31st is not pushed into the next month by UTC.
/// </summary>
public sealed record GetSalesDashboardQuery(
    DateOnly? Month = null,
    DateOnly? CompareMonth = null,
    string? TimeZone = null) : IRequest<Result<SalesDashboardResponse>>
{
    public const string DefaultTimeZone = "America/Sao_Paulo";
}
