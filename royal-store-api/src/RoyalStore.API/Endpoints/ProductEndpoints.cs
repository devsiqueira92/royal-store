using MediatR;
using Microsoft.AspNetCore.Mvc;
using RoyalStore.API.Extensions;
using RoyalStore.Application.Products.Commands.AddProductPhoto;
using RoyalStore.Application.Products.Commands.AddProductVariant;
using RoyalStore.Application.Products.Commands.AdjustVariantStock;
using RoyalStore.Application.Products.Queries.GetProductCostHistory;
using RoyalStore.Application.Products.Queries.GetProductStockMovements;
using RoyalStore.Domain.Permissions;
using RoyalStore.Application.Products.Commands.CreateProduct;
using RoyalStore.Application.Products.Commands.DeleteProduct;
using RoyalStore.Application.Products.Commands.DisableProduct;
using RoyalStore.Application.Products.Commands.EditProduct;
using RoyalStore.Application.Products.Commands.EnableProduct;
using RoyalStore.Application.Products.Commands.RemoveProductPhoto;
using RoyalStore.Application.Products.Commands.RemoveProductPrice;
using RoyalStore.Application.Products.Commands.RemoveProductVariant;
using RoyalStore.Application.Products.Commands.SetDefaultPrices;
using RoyalStore.Application.Products.Commands.SetProductCoverPhoto;
using RoyalStore.Application.Products.Commands.UpdateProductVariant;
using RoyalStore.Application.Products.Queries.GetProductById;
using RoyalStore.Application.Common.Pagination;
using RoyalStore.Application.Products.Queries.GetProducts;
using RoyalStore.Application.Products.Queries.GetProductsByIds;
using RoyalStore.Application.Products.Queries.GetProductsSummary;
using RoyalStore.Domain.Catalog;
using RoyalStore.Domain.Const;

namespace RoyalStore.API.Endpoints;

public sealed class ProductEndpoints : IEndpointDefinition
{
    public void RegisterEndpoints(WebApplication app)
    {
        var routes = app.MapGroup("api/products")
            .WithTags("Products")
            .RequireAuthorization(PolicyNames.AdminOrManager);

        routes.MapPost("", Create);
        routes.MapPut("{id:guid}", Update);
        routes.MapPatch("{id:guid}/disable", Disable);
        routes.MapPatch("{id:guid}/enable", Enable);
        routes.MapDelete("{id:guid}", Delete);
        routes.MapGet("", GetAll);
        routes.MapGet("summary", GetSummary);
        routes.MapGet("by-ids", GetByIds);
        routes.MapGet("{id:guid}", GetById);

        routes.MapPost("{id:guid}/variants", AddVariant);
        routes.MapPut("{id:guid}/variants/{variantId:guid}", UpdateVariant);
        routes.MapDelete("variants/{variantId:guid}", RemoveVariant);

        // Stock history and manual corrections (074 US2, US4).
        routes.MapGet("{id:guid}/stock-movements", GetStockMovements)
            .RequireAuthorization(PolicyNames.Permission(Permission.InventoryView));
        routes.MapGet("{id:guid}/cost-history", GetCostHistory)
            .RequireAuthorization(PolicyNames.Permission(Permission.InventoryView));
        routes.MapPost("{id:guid}/variants/{variantId:guid}/stock-adjustments", AdjustStock)
            .RequireAuthorization(PolicyNames.Permission(Permission.InventoryAdjust));

        routes.MapPut("prices/default", SetDefaultPrices);
        routes.MapDelete("{id:guid}/prices/{priceListId:guid}", RemovePrice);

        routes.MapPost("{id:guid}/photos", AddPhoto);
        routes.MapDelete("{id:guid}/photos/{photoId:guid}", RemovePhoto);
        routes.MapPatch("{id:guid}/photos/{photoId:guid}/cover", SetCoverPhoto);
    }

    private static async Task<IResult> Create(
        IMediator mediator,
        CreateProductCommand command,
        CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return result.ToHttpResult(r => TypedResults.Created($"/api/products/{r.Id}", r));
    }

    private static async Task<IResult> Update(
        Guid id,
        IMediator mediator,
        EditProductCommand command,
        CancellationToken ct)
    {
        var result = await mediator.Send(command with { Id = id }, ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    /// <summary>Prices on the default list, all or none; the lists based on it follow by their percentage.</summary>
    private static async Task<IResult> SetDefaultPrices(
        IMediator mediator, SetDefaultPricesCommand command, CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return result.ToHttpResult(() => TypedResults.NoContent());
    }

    private static async Task<IResult> RemovePrice(
        Guid id, Guid priceListId, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new RemoveProductPriceCommand(id, priceListId), ct);
        return result.ToHttpResult(() => TypedResults.NoContent());
    }

    private static async Task<IResult> Disable(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new DisableProductCommand(id), ct);
        return result.ToHttpResult(() => TypedResults.NoContent());
    }

    private static async Task<IResult> Enable(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new EnableProductCommand(id), ct);
        return result.ToHttpResult(() => TypedResults.NoContent());
    }

    /// <summary>Hard delete. Sales and reports keep what was sold: sale lines are snapshots.</summary>
    private static async Task<IResult> Delete(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new DeleteProductCommand(id), ct);
        return result.ToHttpResult(() => TypedResults.NoContent());
    }

    private static async Task<IResult> GetAll(
        bool? isActive,
        Guid? categoryId,
        StockStatus? stockStatus,
        Guid? supplierId,
        string? search,
        bool? stagnant,
        [FromQuery(Name = "cursor")] string? cursor,
        [FromQuery(Name = "page-size")] int? pageSize,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(
            new GetProductsQuery(isActive, categoryId, stockStatus, supplierId, search,
                new PageRequest(cursor, pageSize), Stagnant: stagnant ?? false), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    /// <summary>Full products for a selection (label printing): <c>?ids=a&amp;ids=b</c>.</summary>
    private static async Task<IResult> GetByIds(
        [FromQuery(Name = "ids")] Guid[] ids,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(new GetProductsByIdsQuery(ids), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetById(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetProductByIdQuery(id), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetSummary(
        Guid? categoryId,
        Guid? supplierId,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(new GetProductsSummaryQuery(categoryId, supplierId), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> AddVariant(
        Guid id,
        IMediator mediator,
        AddProductVariantCommand command,
        CancellationToken ct)
    {
        var result = await mediator.Send(command with { ProductId = id }, ct);
        return result.ToHttpResult(r => TypedResults.Created($"/api/products/{id}/variants/{r.Id}", r));
    }

    private static async Task<IResult> UpdateVariant(
        Guid id,
        Guid variantId,
        IMediator mediator,
        UpdateProductVariantCommand command,
        CancellationToken ct)
    {
        var result = await mediator.Send(command with { ProductId = id, VariantId = variantId }, ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> RemoveVariant(
        Guid variantId,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(new RemoveProductVariantCommand(variantId), ct);
        return result.ToHttpResult(() => TypedResults.NoContent());
    }

    private static async Task<IResult> AddPhoto(
        Guid id,
        IMediator mediator,
        AddProductPhotoCommand command,
        CancellationToken ct)
    {
        var result = await mediator.Send(command with { ProductId = id }, ct);
        return result.ToHttpResult(r => TypedResults.Created($"/api/products/{id}/photos/{r.Id}", r));
    }

    private static async Task<IResult> RemovePhoto(
        Guid id,
        Guid photoId,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(new RemoveProductPhotoCommand(id, photoId), ct);
        return result.ToHttpResult(() => TypedResults.NoContent());
    }

    private static async Task<IResult> SetCoverPhoto(
        Guid id,
        Guid photoId,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(new SetProductCoverPhotoCommand(id, photoId), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetStockMovements(
        Guid id,
        [FromQuery(Name = "cursor")] string? cursor,
        [FromQuery(Name = "page-size")] int? pageSize,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(
            new GetProductStockMovementsQuery(id, new PageRequest(cursor, pageSize)), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetCostHistory(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetProductCostHistoryQuery(id), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    /// <summary>The counted quantity and why it differs (074 FR-019).</summary>
    public sealed record StockAdjustmentRequest(decimal CountedQuantity, string Reason);

    private static async Task<IResult> AdjustStock(
        Guid id,
        Guid variantId,
        StockAdjustmentRequest request,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(
            new AdjustVariantStockCommand(id, variantId, request.CountedQuantity, request.Reason), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }
}
