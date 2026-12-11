using MediatR;
using Microsoft.AspNetCore.Mvc;
using RoyalStore.API.Extensions;
using RoyalStore.Application.Fiscal.Commands.ReissueFiscalInvoice;
using RoyalStore.Application.Common.Pagination;
using RoyalStore.Application.DTOs;
using RoyalStore.Application.Sales.DTOs;
using RoyalStore.Application.Loyalty.Commands.ReverseSaleCashback;
using RoyalStore.Application.Sales.Commands.RegisterSale;
using RoyalStore.Application.Sales.Queries.GetPosProducts;
using RoyalStore.Application.Sales.Queries.GetSaleDetails;
using RoyalStore.Application.Sales.Queries.GetSalePriceListOptions;
using RoyalStore.Application.Sales.Queries.GetSaleReceipt;
using RoyalStore.Application.Sales.Queries.GetSalesList;
using RoyalStore.Domain.Const;
using RoyalStore.Domain.Permissions;

namespace RoyalStore.API.Endpoints;

public sealed class SaleEndpoints : IEndpointDefinition
{
    public void RegisterEndpoints(WebApplication app)
    {
        var routes = app.MapGroup("api/sales").WithTags("Sales");
        // Selling: whoever holds sales.create (every Admin; Sellers by baseline; others by grant).
        var sell = PolicyNames.Permission(Permission.SalesCreate);

        routes.MapPost("", RegisterSale).RequireAuthorization(sell);
        routes.MapGet("", GetAll).RequireAuthorization(PolicyNames.Permission(Permission.ReportsViewFinancials));
        routes.MapGet("products", GetProducts).RequireAuthorization(sell)
            .Produces<CursorPageResponse<PosProductDto>>()
            .ProducesValidationProblem();
        // POST: the cart to price travels in the body.
        routes.MapPost("price-list-options", GetPriceListOptions).RequireAuthorization(sell).AllowWhenReadOnly();
        routes.MapGet("{id:guid}", GetById).RequireAuthorization(PolicyNames.Permission(Permission.ReportsViewFinancials));

        routes.MapPost("{id:guid}/cashback/reversal", ReverseCashback)
            .RequireAuthorization(PolicyNames.Permission(Permission.SalesRefund));

        // A rejected NFC-e, issued again with the products' current fiscal data.
        routes.MapPost("{id:guid}/invoice/reissue", ReissueInvoice).RequireAuthorization(PolicyNames.Admin)
            .RequireFiscalFeature();

        routes.MapGet("{id:guid}/receipt", GetReceipt).RequireAuthorization(PolicyNames.Permission(Permission.SalesCreate));
    }

    private static async Task<IResult> GetById(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetSaleDetailsQuery(id), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    /// <summary>202: the NFC-e is back in the queue; the sale shows the outcome when the worker is done.</summary>
    private static async Task<IResult> ReissueInvoice(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new ReissueFiscalInvoiceCommand(id), ct);
        return result.ToHttpResult(() => TypedResults.Accepted($"/api/sales/{id}"));
    }

    private static async Task<IResult> GetReceipt(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetSaleReceiptQuery(id), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetAll(
        [FromQuery(Name = "seller-name")] string? sellerName,
        [FromQuery(Name = "customer-name")] string? customerName,
        [FromQuery(Name = "sold-from")] DateOnly? soldFrom,
        [FromQuery(Name = "sold-to")] DateOnly? soldTo,
        [FromQuery(Name = "fulfillment-mode")] string? fulfillmentMode,
        [FromQuery(Name = "cursor")] string? cursor,
        [FromQuery(Name = "page-size")] int? pageSize,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(
            new GetSalesListQuery(sellerName, customerName, soldFrom, soldTo, fulfillmentMode,
                new PageRequest(cursor, pageSize)), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> RegisterSale (
        RegisterSaleCommand command,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> ReverseCashback(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new ReverseSaleCashbackCommand(id), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    /// <summary>Query string of <c>GET api/sales/products</c>.</summary>
    public sealed record PosProductsRequest(
        [property: FromQuery(Name = "category-id")] Guid? CategoryId,
        [property: FromQuery(Name = "in-stock")] bool? InStock,
        [property: FromQuery(Name = "search")] string? Search,
        [property: FromQuery(Name = "cursor")] string? Cursor,
        [property: FromQuery(Name = "page-size")] int? PageSize);

    private static async Task<IResult> GetProducts(
        [AsParameters] PosProductsRequest request,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(
            new GetPosProductsQuery(request.CategoryId, request.InStock ?? false, request.Search,
                new PageRequest(request.Cursor, request.PageSize)), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetPriceListOptions(
        GetSalePriceListOptionsQuery query,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(query, ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }
}
