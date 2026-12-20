using MediatR;
using RoyalStore.Application.Dashboard.DTOs;
using RoyalStore.Application.Dashboard.Queries.GetSalesDashboard;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Dashboard.Queries.GetPurchasesDashboard;

/// <summary>
/// Purchases of <paramref name="Month"/> (default: the current month) against
/// <paramref name="CompareMonth"/> (default: the month before). <paramref name="TimeZone"/> (IANA id)
/// only decides which day is today, for the current month and its cut-off.
/// </summary>
public sealed record GetPurchasesDashboardQuery(
    DateOnly? Month = null,
    DateOnly? CompareMonth = null,
    string? TimeZone = null) : IRequest<Result<PurchasesDashboardResponse>>
{
    public const string DefaultTimeZone = GetSalesDashboardQuery.DefaultTimeZone;
}
