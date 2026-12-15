using Microsoft.AspNetCore.Mvc;
using MediatR;
using RoyalStore.API.Extensions;
using RoyalStore.Application.Customers.Commands.AddCustomerAddress;
using RoyalStore.Application.Customers.Commands.CreateCustomer;
using RoyalStore.Application.Customers.Commands.DeactivateCustomer;
using RoyalStore.Application.Customers.Commands.DeactivateCustomerAddress;
using RoyalStore.Application.Customers.Commands.ReactivateCustomer;
using RoyalStore.Application.Customers.Commands.ReactivateCustomerAddress;
using RoyalStore.Application.Customers.Commands.UpdateCustomer;
using RoyalStore.Application.Customers.Commands.UpdateCustomerAddress;
using RoyalStore.Application.Customers.Queries.GetContactTerms;
using RoyalStore.Application.Customers.Queries.GetCustomerById;
using RoyalStore.Application.Customers.Queries.GetCustomerCashbackBalance;
using RoyalStore.Application.Customers.Queries.GetCustomerCashbackHistory;
using RoyalStore.Application.Customers.Queries.GetCustomerPurchaseHistory;
using RoyalStore.Application.Customers.Queries.GetCustomers;
using RoyalStore.Application.Customers.DTOs;
using RoyalStore.Application.Customers.Queries.SearchCustomers;
using RoyalStore.Domain.Const;
using RoyalStore.Domain.Permissions;

namespace RoyalStore.API.Endpoints;

public sealed class CustomerEndpoints : IEndpointDefinition
{
    public void RegisterEndpoints(WebApplication app)
    {
        var routes = app.MapGroup("api/customers")
            .WithTags("Customers");

        // Role baselines (RolePermissions) keep the access the old role policies gave: managers hold
        // create/edit/view, sellers view. Anyone else gets them through an individual grant.
        var create = PolicyNames.Permission(Permission.CustomersCreate);
        var edit = PolicyNames.Permission(Permission.CustomersEdit);
        var view = PolicyNames.Permission(Permission.CustomersView);

        routes.MapPost("", Create).RequireAuthorization(create);
        routes.MapPut("{id:guid}", Update).RequireAuthorization(edit);
        routes.MapPatch("{id:guid}/deactivate", Deactivate).RequireAuthorization(edit);
        routes.MapPatch("{id:guid}/reactivate", Reactivate).RequireAuthorization(edit);

        routes.MapPost("{id:guid}/addresses", AddAddress).RequireAuthorization(edit);
        routes.MapPut("{id:guid}/addresses/{addressId:guid}", UpdateAddress).RequireAuthorization(edit);
        routes.MapPatch("{id:guid}/addresses/{addressId:guid}/deactivate", DeactivateAddress).RequireAuthorization(edit);
        routes.MapPatch("{id:guid}/addresses/{addressId:guid}/reactivate", ReactivateAddress).RequireAuthorization(edit);

        routes.MapGet("", GetAll).RequireAuthorization(view);
        routes.MapGet("search", Search).RequireAuthorization(view);
        routes.MapGet("contact-terms", GetContactTerms).RequireAuthorization(view);
        routes.MapGet("{id:guid}", GetById).RequireAuthorization(view);
        routes.MapGet("{id:guid}/cashback-balance", GetCashbackBalance).RequireAuthorization(view);
        routes.MapGet("{id:guid}/cashback-history", GetCashbackHistory).RequireAuthorization(view);
        routes.MapGet("{id:guid}/purchases", GetPurchases)
            .Produces<CustomerPurchaseHistoryResponse>()
            .RequireAuthorization(view);
    }

    private static async Task<IResult> Create(
        IMediator mediator,
        CreateCustomerCommand command,
        CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return result.ToHttpResult(r => TypedResults.Created($"/api/customers/{r.Id}", r));
    }

    private static async Task<IResult> Update(
        Guid id,
        IMediator mediator,
        UpdateCustomerCommand command,
        CancellationToken ct)
    {
        var result = await mediator.Send(command with { Id = id }, ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> Deactivate(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new DeactivateCustomerCommand(id), ct);
        return result.ToHttpResult(() => TypedResults.NoContent());
    }

    private static async Task<IResult> Reactivate(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new ReactivateCustomerCommand(id), ct);
        return result.ToHttpResult(() => TypedResults.NoContent());
    }

    // Returns the created addresses as an array, in the order sent (046 FR-024).
    ///Deprecated: This endpoint is deprecated and will be removed in a future release. Use the new endpoint for adding a single address instead.
    private static async Task<IResult> AddAddress(
        Guid id,
        IMediator mediator,
        AddCustomerAddressCommand command,
        CancellationToken ct)
    {
        var result = await mediator.Send(command with { CustomerId = id }, ct);
        return result.ToHttpResult(r => TypedResults.Created($"/api/customers/{id}", r));
    }

    ///Deprecated: This endpoint is deprecated and will be removed in a future release. Use the new endpoint for adding a single address instead.
    private static async Task<IResult> UpdateAddress(
        Guid id,
        Guid addressId,
        IMediator mediator,
        UpdateCustomerAddressCommand command,
        CancellationToken ct)
    {
        var result = await mediator.Send(command with { CustomerId = id, AddressId = addressId }, ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    // Unlike the customer deactivate/reactivate routes (204), these return the resulting address (045 FR-014).
    private static async Task<IResult> DeactivateAddress(Guid id, Guid addressId, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new DeactivateCustomerAddressCommand(id, addressId), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> ReactivateAddress(Guid id, Guid addressId, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new ReactivateCustomerAddressCommand(id, addressId), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetAll(IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetCustomersQuery(), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    /// <summary>Up to 5 active customers matching <paramref name="search"/> on name, document or phone.</summary>
    private static async Task<IResult> Search(
        [FromQuery] string? search,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(new SearchCustomersQuery(search), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    /// <summary>The published texts a customer accepts to be phoned with offers and gifts, the current one last.</summary>
    private static async Task<IResult> GetContactTerms(IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetContactTermsQuery(), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetById(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetCustomerByIdQuery(id), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetCashbackBalance(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetCustomerCashbackBalanceQuery(id), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    private static async Task<IResult> GetCashbackHistory(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetCustomerCashbackHistoryQuery(id), ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }

    /// <summary>RFM summary of every sale of the customer, plus the latest <paramref name="take"/> sales (default 10, at most 50).</summary>
    private static async Task<IResult> GetPurchases(
        Guid id,
        [FromQuery] int? take,
        IMediator mediator,
        CancellationToken ct)
    {
        var query = new GetCustomerPurchaseHistoryQuery(id, take ?? GetCustomerPurchaseHistoryQuery.DefaultTake);
        var result = await mediator.Send(query, ct);
        return result.ToHttpResult(r => TypedResults.Ok(r));
    }
}
