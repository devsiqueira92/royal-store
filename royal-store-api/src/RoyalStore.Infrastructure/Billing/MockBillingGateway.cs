using System.Collections.Concurrent;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Domain.Billing;
using RoyalStore.Domain.Common;
using RoyalStore.Infrastructure.Billing.Stripe;
using StripeSdk = Stripe;

namespace RoyalStore.Infrastructure.Billing;

/// <summary>
/// In-memory stand-in for Stripe, for local development and tests (<c>Billing:Provider</c> other than
/// <c>Stripe</c>). Ids look like Stripe's. Webhooks: Stripe-shaped JSON (e.g. Stripe CLI fixtures) is read
/// without a signature only when <c>Billing:Mock:AcceptUnsignedWebhooks</c> is true, so a misconfigured
/// production can never take unsigned events.
/// </summary>
public sealed class MockBillingGateway(IConfiguration configuration, TimeProvider timeProvider,
    ILogger<MockBillingGateway> logger) : IBillingGateway
{
    private static readonly ConcurrentDictionary<string, string> Created = new();

    public Task<Result<string>> CreateCustomerAsync(BillingCustomer customer, CancellationToken ct = default) =>
        Ok(Created.GetOrAdd($"customer-{customer.TenantId}", _ => $"cus_mock{Suffix()}"));

    public Task<Result<ProviderSubscriptionSnapshot>> CreateBaseSubscriptionAsync(BaseSubscriptionRequest request,
        CancellationToken ct = default)
    {
        var now = timeProvider.GetUtcNow();
        var id = Created.GetOrAdd($"subscription-{request.TenantId}", _ => $"sub_mock{Suffix()}");
        var trialEnd = request.TrialDays > 0 ? now.AddDays(request.TrialDays) : (DateTimeOffset?)null;

        logger.LogInformation("Mock billing: subscription {SubscriptionId} for tenant {TenantId}.", id, request.TenantId);
        return Task.FromResult(Result<ProviderSubscriptionSnapshot>.Success(new ProviderSubscriptionSnapshot(
            id, request.CustomerId,
            trialEnd is null ? SubscriptionStatus.Active : SubscriptionStatus.Trialing,
            trialEnd, trialEnd ?? now.AddMonths(1), false,
            [$"si_mockbase{Suffix()}"], request.CouponIds, request.TenantId, now)));
    }

    public Task<Result<string>> AddIntegrationAddonAsync(Guid tenantId, string subscriptionId, string priceId,
        Guid requestId, CancellationToken ct = default) =>
        Ok(Created.GetOrAdd($"addon-{requestId}", _ => $"si_mock{Suffix()}"));

    public Task<Result> RemoveIntegrationAddonAsync(string subscriptionItemId, CancellationToken ct = default) =>
        Task.FromResult(Result.Success());

    public Task<Result> ApplyCouponAsync(string subscriptionId, IReadOnlyList<string> couponIds,
        CancellationToken ct = default) =>
        Task.FromResult(Result.Success());

    public Task<Result<string>> CreateCouponAsync(CouponDefinition coupon, CancellationToken ct = default) =>
        Ok(Created.GetOrAdd($"coupon-{coupon.CouponId}", _ => $"mock_{coupon.Code}"));

    public Task<Result<string>> CreatePortalSessionAsync(string customerId, string returnUrl, CancellationToken ct = default) =>
        Ok($"https://billing.stripe.com/p/session/mock_{customerId}");

    /// <summary>No publishable key: the app shows that the card form needs the Stripe provider.</summary>
    public Task<Result<PaymentMethodSession>> CreatePaymentMethodSessionAsync(Guid tenantId, string customerId,
        string returnUrl, CancellationToken ct = default)
    {
        logger.LogInformation("Mock billing: payment method session for tenant {TenantId}.", tenantId);
        return Task.FromResult(Result<PaymentMethodSession>.Success(
            new PaymentMethodSession($"cs_test_mock{Suffix()}_secret", null)));
    }

    public Task<Result> UsePaymentMethodAsync(string customerId, string subscriptionId, string setupIntentId,
        CancellationToken ct = default)
    {
        logger.LogInformation("Mock billing: payment method from {SetupIntentId} set on {SubscriptionId}.",
            setupIntentId, subscriptionId);
        return Task.FromResult(Result.Success());
    }

    /// <summary>The mock keeps no provider state: the event payload is used as is.</summary>
    public Task<Result<ProviderSubscriptionSnapshot?>> GetSubscriptionAsync(string subscriptionId,
        CancellationToken ct = default) =>
        Task.FromResult(Result<ProviderSubscriptionSnapshot?>.Success(null));

    public Task<Result<InvoicePaymentSession>> CreateInvoicePaymentAsync(string customerId, string invoiceId,
        CancellationToken ct = default) =>
        Task.FromResult(Result<InvoicePaymentSession>.Success(
            new InvoicePaymentSession($"pi_mock{Suffix()}_secret_mock", null, 0, "brl")));

    /// <summary>The mock keeps no provider state: the local record is the only one.</summary>
    public Task<Result<ProviderSubscriptionSnapshot?>> SetCancelAtPeriodEndAsync(string subscriptionId, bool cancel,
        CancellationToken ct = default)
    {
        logger.LogInformation("Mock billing: subscription {SubscriptionId} cancel at period end = {Cancel}.",
            subscriptionId, cancel);
        return Task.FromResult(Result<ProviderSubscriptionSnapshot?>.Success(null));
    }

    public Result<BillingWebhookEvent> ParseWebhookEvent(string payload, string? signatureHeader)
    {
        if (!configuration.GetValue("Billing:Mock:AcceptUnsignedWebhooks", false))
            return Error.Unauthorized("billing.webhook_signature_invalid", "Unsigned webhooks are disabled.");

        try
        {
            return StripeEventMapper.ToWebhookEvent(
                StripeSdk.EventUtility.ParseEvent(payload, throwOnApiVersionMismatch: false));
        }
        catch (Exception ex) when (ex is StripeSdk.StripeException or Newtonsoft.Json.JsonException or System.Text.Json.JsonException)
        {
            return Error.Validation("billing.webhook_invalid", "Unreadable webhook payload.");
        }
    }

    private static string Suffix() => Guid.NewGuid().ToString("N")[..14];

    private static Task<Result<string>> Ok(string value) => Task.FromResult(Result<string>.Success(value));
}
