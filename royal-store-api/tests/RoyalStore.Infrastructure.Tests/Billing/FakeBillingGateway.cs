using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Domain.Billing;
using RoyalStore.Domain.Common;

namespace RoyalStore.Infrastructure.Tests.Billing;

/// <summary>
/// Provider stand-in for handler tests: records what the handlers ask, and answers subscription reads from
/// <see cref="Current"/> (absent = the provider cannot be asked, as the mock).
/// </summary>
internal sealed class FakeBillingGateway : IBillingGateway
{
    public Dictionary<string, ProviderSubscriptionSnapshot> Current { get; } = [];
    public List<(string Subscription, IReadOnlyList<string> Coupons)> Applied { get; } = [];
    public List<(string Customer, string Subscription, string SetupIntent)> PaymentMethodsUsed { get; } = [];
    public Error? FailReads { get; set; }

    public Task<Result<ProviderSubscriptionSnapshot?>> GetSubscriptionAsync(string subscriptionId, CancellationToken ct = default) =>
        Task.FromResult(FailReads is { } error
            ? Result<ProviderSubscriptionSnapshot?>.Failure(error)
            : Result<ProviderSubscriptionSnapshot?>.Success(Current.GetValueOrDefault(subscriptionId)));

    public Task<Result> ApplyCouponAsync(string subscriptionId, IReadOnlyList<string> couponIds, CancellationToken ct = default)
    {
        Applied.Add((subscriptionId, couponIds));
        return Task.FromResult(Result.Success());
    }

    public Task<Result> UsePaymentMethodAsync(string customerId, string subscriptionId, string setupIntentId,
        CancellationToken ct = default)
    {
        PaymentMethodsUsed.Add((customerId, subscriptionId, setupIntentId));
        return Task.FromResult(Result.Success());
    }

    public Task<Result<string>> CreateCustomerAsync(BillingCustomer customer, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<Result<ProviderSubscriptionSnapshot>> CreateBaseSubscriptionAsync(BaseSubscriptionRequest request, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<Result<string>> AddIntegrationAddonAsync(Guid tenantId, string subscriptionId, string priceId, Guid requestId, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<Result> RemoveIntegrationAddonAsync(string subscriptionItemId, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<Result<string>> CreateCouponAsync(CouponDefinition coupon, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<Result<string>> CreatePortalSessionAsync(string customerId, string returnUrl, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<Result<PaymentMethodSession>> CreatePaymentMethodSessionAsync(Guid tenantId, string customerId, string returnUrl, CancellationToken ct = default) => throw new NotSupportedException();
    public List<(string Subscription, bool Cancel)> CancellationsSet { get; } = [];

    public Task<Result<ProviderSubscriptionSnapshot?>> SetCancelAtPeriodEndAsync(string subscriptionId, bool cancel,
        CancellationToken ct = default)
    {
        CancellationsSet.Add((subscriptionId, cancel));
        return Task.FromResult(Result<ProviderSubscriptionSnapshot?>.Success(
            Current.TryGetValue(subscriptionId, out var current) ? current with { CancelAtPeriodEnd = cancel } : null));
    }

    public Task<Result<InvoicePaymentSession>> CreateInvoicePaymentAsync(string customerId, string invoiceId, CancellationToken ct = default) => throw new NotSupportedException();
    public Result<BillingWebhookEvent> ParseWebhookEvent(string payload, string? signatureHeader) => throw new NotSupportedException();
}
