using MediatR;
using Microsoft.AspNetCore.Mvc;
using RoyalStore.API.Extensions;
using RoyalStore.Application.Fiscal.Commands.ReissueFiscalInvoice;
using RoyalStore.Application.Common.Pagination;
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
        routes.MapPost("", RegisterSale).RequireAuthorization(PolicyNames.Admin);
        routes.MapGet("", GetAll).RequireAuthorization(PolicyNames.Permission(Permission.ReportsViewFinancials));
        routes.MapGet("products", GetProducts).RequireAuthorization(PolicyNames.Admin);
        // POST: the cart to price travels in the body.
        routes.MapPost("price-list-options", GetPriceListOptions).RequireAuthorization(PolicyNames.Admin).AllowWhenReadOnly();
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

    private static async Task<IResult> GetProducts(
        [FromQuery(Name = "category-id")] Guid? categoryId,
        [FromQuery(Name = "in-stock")] bool? inStock,
        [FromQuery(Name = "search")] string? search,
        [FromQuery(Name = "cursor")] string? cursor,
        [FromQuery(Name = "page-size")] int? pageSize,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(
            new GetPosProductsQuery(categoryId, inStock ?? false, search, new PageRequest(cursor, pageSize)), ct);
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
