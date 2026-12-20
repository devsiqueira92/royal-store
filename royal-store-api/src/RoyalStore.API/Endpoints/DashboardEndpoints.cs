using System.Globalization;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using RoyalStore.API.Extensions;
using RoyalStore.Application.Dashboard.DTOs;
using RoyalStore.Application.Dashboard.Queries.GetAtRiskCustomers;
using RoyalStore.Application.Dashboard.Queries.GetPurchasesDashboard;
using RoyalStore.Application.Dashboard.Queries.GetSalesDashboard;
using RoyalStore.Application.Dashboard.Queries.GetSetupChecklist;
using RoyalStore.Application.Dashboard.Queries.GetStagnantProducts;
using RoyalStore.Domain.Const;
using RoyalStore.Domain.Permissions;

namespace RoyalStore.API.Endpoints;

/// <summary>Management dashboard (069): the store's results, gated like the other financial reports.</summary>
public sealed class DashboardEndpoints : IEndpointDefinition
{
    public void RegisterEndpoints(WebApplication app)
    {
        var routes = app.MapGroup("api/dashboard").WithTags("Dashboard");

        routes.MapGet("sales", GetSales)
            .RequireAuthorization(PolicyNames.Permission(Permission.ReportsViewFinancials));

        // What the store spent on goods, and its stock at cost (074 phase 4).
        routes.MapGet("purchases", GetPurchases)
            .RequireAuthorization(PolicyNames.Permission(Permission.ReportsViewFinancials));

        // Stock valued at cost: same gate as the other financial figures.
        routes.MapGet("stagnant-products", GetStagnantProducts)
            .RequireAuthorization(PolicyNames.Permission(Permission.ReportsViewFinancials));

        // What customers spent: same gate as the other financial figures.
        routes.MapGet("at-risk-customers", GetAtRiskCustomers)
            .Produces<AtRiskCustomersResponse>()
            .RequireAuthorization(PolicyNames.Permission(Permission.ReportsViewFinancials));

        // Only yes/no flags, no figures: every signed-in user sees the setup checklist.
        routes.MapGet("setup-checklist", GetSetupChecklist).RequireAuthorization();
    }

    private static async Task<IResult> GetSetupChecklist(IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetSetupChecklistQuery(), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetAtRiskCustomers(
        [FromQuery(Name = "take")] int? take,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(
            new GetAtRiskCustomersQuery(take ?? GetAtRiskCustomersQuery.DefaultTake), ct);

        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetStagnantProducts(
        [FromQuery(Name = "days")] int? days,
        [FromQuery(Name = "take")] int? take,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(
            new GetStagnantProductsQuery(
                days ?? GetStagnantProductsQuery.DefaultDays,
                take ?? GetStagnantProductsQuery.DefaultTake),
            ct);

        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetSales(
        [FromQuery(Name = "month")] string? month,
        [FromQuery(Name = "compare-month")] string? compareMonth,
        [FromQuery(Name = "time-zone")] string? timeZone,
        IMediator mediator,
        CancellationToken ct)
    {
        if (!TryParseMonth(month, out var parsedMonth) || !TryParseMonth(compareMonth, out var parsedCompare))
        {
            return Results.BadRequest(new
            {
                Code = "dashboard.month_invalid",
                Message = "Months must be in yyyy-MM format.",
            });
        }

        var result = await mediator.Send(
            new GetSalesDashboardQuery(parsedMonth, parsedCompare, string.IsNullOrWhiteSpace(timeZone) ? null : timeZone), ct);

        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetPurchases(
        [FromQuery(Name = "month")] string? month,
        [FromQuery(Name = "compare-month")] string? compareMonth,
        [FromQuery(Name = "time-zone")] string? timeZone,
        IMediator mediator,
        CancellationToken ct)
    {
        if (!TryParseMonth(month, out var parsedMonth) || !TryParseMonth(compareMonth, out var parsedCompare))
        {
            return Results.BadRequest(new
            {
                Code = "dashboard.month_invalid",
                Message = "Months must be in yyyy-MM format.",
            });
        }

        var result = await mediator.Send(
            new GetPurchasesDashboardQuery(parsedMonth, parsedCompare, string.IsNullOrWhiteSpace(timeZone) ? null : timeZone), ct);

        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    /// <summary>Blank is valid (the default month applies); anything else must be <c>yyyy-MM</c>.</summary>
    private static bool TryParseMonth(string? value, out DateOnly? month)
    {
        month = null;
        if (string.IsNullOrWhiteSpace(value))
            return true;

        if (!DateOnly.TryParseExact(value + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var parsed))
            return false;

        month = parsed;
        return true;
    }
}
