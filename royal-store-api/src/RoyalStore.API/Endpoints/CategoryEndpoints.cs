using MediatR;
using RoyalStore.API.Extensions;
using RoyalStore.Application.Categories.Commands.CreateCategory;
using RoyalStore.Application.Categories.Commands.DeleteCategory;
using RoyalStore.Application.Categories.Commands.DisableCategory;
using RoyalStore.Application.Categories.Queries.GetCategories;
using RoyalStore.Application.Categories.Queries.GetCategoryById;
using RoyalStore.Application.Categories.Commands.UpdateCategory;
using RoyalStore.Application.Categories.DTOs;
using RoyalStore.Domain.Const;
using RoyalStore.Domain.Permissions;

namespace RoyalStore.API.Endpoints;

public sealed class CategoryEndpoints : IEndpointDefinition
{
    public void RegisterEndpoints(WebApplication app)
    {
        var routes = app.MapGroup("api/categories").WithTags("Categories");

        routes.MapPost("", Create).RequireAuthorization(PolicyNames.Admin)
            .Produces<CategoryResponse>(StatusCodes.Status201Created).ProducesValidationProblem();
        routes.MapPut("{id:guid}", Update).RequireAuthorization(PolicyNames.Admin)
            .Produces<CategoryResponse>().ProducesValidationProblem();
        routes.MapPatch("{id:guid}/disable", Disable).RequireAuthorization(PolicyNames.Admin)
            .Produces(StatusCodes.Status204NoContent);
        routes.MapDelete("{id:guid}", Delete).RequireAuthorization(PolicyNames.Admin)
            .Produces(StatusCodes.Status204NoContent);
        // Also read by the POS category filter: whoever can sell.
        routes.MapGet("", GetAll).RequireAuthorization(PolicyNames.Permission(Permission.SalesCreate))
            .Produces<IReadOnlyList<CategoryResponse>>();
        routes.MapGet("{id:guid}", GetById).RequireAuthorization(PolicyNames.Admin)
            .Produces<CategoryResponse>();
    }

    private static async Task<IResult> Create(
        IMediator mediator,
        CreateCategoryCommand command,
        CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return result.ToHttpResult(r => TypedResults.Created($"/api/categories/{r.Id}", r));
    }

    private static async Task<IResult> Update(
        Guid id,
        IMediator mediator,
        UpdateCategoryCommand command,
        CancellationToken ct)
    {
        var result = await mediator.Send(command with { Id = id }, ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> Disable(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new DisableCategoryCommand(id), ct);
        return result.ToHttpResult(() => TypedResults.NoContent());
    }

    private static async Task<IResult> Delete(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new DeleteCategoryCommand(id), ct);
        return result.ToHttpResult(() => TypedResults.NoContent());
    }

    private static async Task<IResult> GetAll(IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetCategoriesQuery(), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetById(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetCategoryByIdQuery(id), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }
}
