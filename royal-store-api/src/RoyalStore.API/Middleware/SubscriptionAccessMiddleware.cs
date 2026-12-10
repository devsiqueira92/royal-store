using RoyalStore.API.Extensions;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Domain.Billing;
using RoyalStore.Domain.Const;

namespace RoyalStore.API.Middleware;

/// <summary>
/// A store past its grace period (or whose subscription ended) is read-only: every write request answers
/// <c>402 Payment Required</c>, except the routes marked <see cref="SubscriptionAccessEndpointExtensions.AllowWhenReadOnly{TBuilder}"/>.
/// Reads always pass, so the store keeps its data in view and can pay. Runs after authentication and authorization,
/// so an anonymous or forbidden request gets its own answer first.
/// </summary>
public sealed class SubscriptionAccessMiddleware(RequestDelegate next)
{
    public const string ReadOnlyCode = "subscription.read_only";

    public async Task InvokeAsync(HttpContext context, ISubscriptionAccessService access)
    {
        if (!MustCheck(context))
        {
            await next(context);
            return;
        }

        var info = await access.GetCurrentAsync(context.RequestAborted);
        if (info.Access != SubscriptionAccess.ReadOnly)
        {
            await next(context);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status402PaymentRequired;
        await context.Response.WriteAsJsonAsync(new
        {
            Code = ReadOnlyCode,
            Message = "The store's subscription is overdue. Pay the open invoice to make changes again.",
        }, context.RequestAborted);
    }

    private static bool MustCheck(HttpContext context)
    {
        var method = context.Request.Method;
        if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method))
            return false;

        var endpoint = context.GetEndpoint();
        if (endpoint is null || endpoint.Metadata.GetMetadata<AllowWhenReadOnlyMetadata>() is not null)
            return false;

        var user = context.User;
        return user.Identity?.IsAuthenticated == true && !user.IsInRole(Role.SuperAdmin);
    }
}
