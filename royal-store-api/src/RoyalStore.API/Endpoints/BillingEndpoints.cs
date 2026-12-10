using System.Security.Claims;
using MediatR;
using RoyalStore.API.Extensions;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Billing.Catalog.Commands;
using RoyalStore.Application.Billing.Catalog.Queries;
using RoyalStore.Application.Billing.Subscriptions.Commands;
using RoyalStore.Application.Billing.Subscriptions.Queries;
using RoyalStore.Application.Billing.Webhooks;
using RoyalStore.Domain.Billing;
using RoyalStore.Domain.Const;

namespace RoyalStore.API.Endpoints;

/// <summary>
/// Subscription billing: the store's own subscription (its admin), the catalog (the platform's SuperAdmin) and the
/// Stripe webhook. Every store route works on the caller's tenant only: no route takes a tenant, customer or
/// subscription id.
/// </summary>
public sealed class BillingEndpoints : IEndpointDefinition
{
    /// <summary>Stripe events are a few KB; anything far larger is not one.</summary>
    private const int MaxWebhookBytes = 512 * 1024;

    public sealed record AddonRequest(string AddonCode);
    public sealed record CouponRequest(string Code);

    /// <param name="CanManageBilling">The caller may pay (the store's admin); others are told to ask them.</param>
    public sealed record AccessResponse(
        SubscriptionAccess Access,
        SubscriptionStatus? Status,
        DateTimeOffset? PastDueSince,
        DateTimeOffset? ReadOnlyFrom,
        bool CanManageBilling);

    public void RegisterEndpoints(WebApplication app)
    {
        var store = app.MapGroup("api/billing").WithTags("Billing").RequireAuthorization(PolicyNames.Admin).AllowWhenReadOnly();

        store.MapGet("subscription", async (IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(new GetMySubscriptionQuery(), ct)).ToHttpResult(r => TypedResults.Ok(r)));
        store.MapGet("addons", async (IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(new GetAvailableAddonsQuery(), ct)).ToHttpResult(r => TypedResults.Ok(r)));
        store.MapPost("subscription/addons", async (AddonRequest body, IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(new AddIntegrationAddonCommand(body.AddonCode), ct))
                .ToHttpResult(r => TypedResults.Accepted((string?)null, r)));
        store.MapDelete("subscription/addons/{addonCode}", async (string addonCode, IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(new RemoveIntegrationAddonCommand(addonCode), ct))
                .ToHttpResult(r => TypedResults.Accepted((string?)null, r)));
        store.MapPost("subscription/coupons", async (CouponRequest body, IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(new RedeemCouponCommand(body.Code), ct)).ToHttpResult(r => TypedResults.Ok(r)));
        store.MapPost("portal-session", async (IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(new CreatePortalSessionCommand(), ct)).ToHttpResult(r => TypedResults.Ok(r)));
        store.MapPost("payment-method-session", async (IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(new CreatePaymentMethodSessionCommand(), ct)).ToHttpResult(r => TypedResults.Ok(r)));
        store.MapPost("invoices/{invoiceId}/payment", async (string invoiceId, IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(new CreateInvoicePaymentCommand(invoiceId), ct)).ToHttpResult(r => TypedResults.Ok(r)));
        store.MapPost("subscription/cancel", async (IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(new SetSubscriptionCancellationCommand(true), ct)).ToHttpResult(TypedResults.NoContent));
        store.MapPost("subscription/resume", async (IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(new SetSubscriptionCancellationCommand(false), ct)).ToHttpResult(TypedResults.NoContent));

        // Any of the store's users: every screen shows whether the store is behind on payment.
        app.MapGet("api/billing/access", async (ClaimsPrincipal user, IMediator mediator, CancellationToken ct) =>
            {
                var info = await mediator.Send(new GetSubscriptionAccessQuery(), ct);
                return TypedResults.Ok(new AccessResponse(info.Access, info.Status, info.PastDueSince, info.ReadOnlyFrom,
                    user.IsInRole(Role.Admin)));
            })
            .WithTags("Billing")
            .RequireAuthorization();

        var admin = app.MapGroup("api/admin/billing").WithTags("BillingAdmin").RequireAuthorization(PolicyNames.SuperAdmin);

        admin.MapGet("catalog", async (IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(new GetBillingCatalogQuery(), ct)).ToHttpResult(r => TypedResults.Ok(r)));
        admin.MapPost("plans", async (CreateSubscriptionPlanCommand command, IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(command, ct)).ToHttpResult(r => TypedResults.Created((string?)null, r)));
        admin.MapPost("addons", async (CreateIntegrationAddonCommand command, IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(command, ct)).ToHttpResult(r => TypedResults.Created((string?)null, r)));
        admin.MapPost("coupons", async (CreateCouponCommand command, IMediator mediator, CancellationToken ct) =>
            (await mediator.Send(command, ct)).ToHttpResult(r => TypedResults.Created((string?)null, r)));

        // Anonymous: Stripe authenticates with the Stripe-Signature HMAC, checked before anything is read.
        app.MapPost("api/billing/stripe/webhook", ReceiveStripeWebhook)
            .WithTags("Billing")
            .AllowAnonymous()
            .DisableAntiforgery();
    }

    /// <summary>
    /// 200 once handled (or already handled: a redelivery). 400 for an unsigned or forged request: Stripe does not
    /// retry it. 500 when handling failed: nothing was saved, and Stripe retries with backoff.
    /// </summary>
    private static async Task<IResult> ReceiveStripeWebhook(
        HttpRequest request, IBillingGateway gateway, IMediator mediator, ILogger<BillingEndpoints> logger,
        CancellationToken ct)
    {
        if (request.ContentLength is > MaxWebhookBytes)
            return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);

        // The signature covers the exact bytes: read the raw body, never a re-serialized model.
        using var reader = new StreamReader(request.Body);
        var payload = await reader.ReadToEndAsync(ct);
        if (payload.Length > MaxWebhookBytes)
            return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);

        var parsed = gateway.ParseWebhookEvent(payload, request.Headers["Stripe-Signature"]);
        if (parsed.IsFailure)
            return Results.BadRequest();

        var result = await mediator.Send(new ProcessBillingWebhookCommand(parsed.Value), ct);
        if (result.IsSuccess)
            return Results.Ok();

        logger.LogWarning("Stripe event {EventId} ({EventType}) not handled: {Error}. Stripe will retry.",
            parsed.Value.Id, parsed.Value.Type, result.Error.Code);
        return Results.StatusCode(StatusCodes.Status500InternalServerError);
    }
}
