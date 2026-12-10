using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Domain.Billing;
using RoyalStore.Domain.Common;
using StripeSdk = Stripe;

namespace RoyalStore.Infrastructure.Billing.Stripe;

/// <summary>
/// <see cref="IBillingGateway"/> over Stripe.net. Every object it creates carries the store's <c>tenant_id</c>
/// metadata, which webhooks are checked against, and an idempotency key derived from the store (or the add-on
/// request), so a retried call never creates a second customer, subscription or item.
/// No card data is ever sent or read here: payment methods are entered on Stripe's pages (Checkout in setup mode,
/// Customer Portal); this class only moves their ids.
/// </summary>
public sealed class StripeBillingService(
    StripeSdk.StripeClient client,
    IOptions<StripeBillingOptions> options,
    TimeProvider timeProvider,
    ILogger<StripeBillingService> logger) : IBillingGateway
{
    private static readonly Error Unavailable =
        Error.Unexpected("billing.provider_unavailable", "The billing provider could not complete the request.");

    private StripeSdk.V1Services Stripe => client.V1;

    public Task<Result<string>> CreateCustomerAsync(BillingCustomer customer, CancellationToken ct = default) =>
        CallAsync("customer.create", async () =>
        {
            var created = await Stripe.Customers.CreateAsync(new StripeSdk.CustomerCreateOptions
            {
                Name = customer.Name,
                Email = customer.Email,
                PreferredLocales = ["pt-BR"],
                Metadata = Metadata(customer.TenantId),
            }, Idempotent($"tenant-{customer.TenantId:N}-customer"), ct);
            return created.Id;
        });

    public Task<Result<ProviderSubscriptionSnapshot>> CreateBaseSubscriptionAsync(BaseSubscriptionRequest request,
        CancellationToken ct = default) =>
        CallAsync("subscription.create", async () =>
        {
            var created = await Stripe.Subscriptions.CreateAsync(new StripeSdk.SubscriptionCreateOptions
            {
                Customer = request.CustomerId,
                Items = [new StripeSdk.SubscriptionItemOptions { Price = request.PriceId }],
                TrialPeriodDays = request.TrialDays > 0 ? request.TrialDays : null,
                // Flexible billing mode: Stripe's default for new subscriptions (accurate prorations, newer features).
                BillingMode = new StripeSdk.SubscriptionBillingModeOptions { Type = "flexible" },
                // No card at signup. If none was saved when the trial ends, Stripe opens the first invoice: the store
                // pays it on the hosted invoice page (link in Stripe's e-mail) or saves a card through Checkout
                // (setup mode), which pays it; meanwhile the subscription is past_due and Smart Retries run.
                TrialSettings = request.TrialDays > 0
                    ? new StripeSdk.SubscriptionTrialSettingsOptions
                    {
                        EndBehavior = new StripeSdk.SubscriptionTrialSettingsEndBehaviorOptions
                        {
                            MissingPaymentMethod = "create_invoice",
                        },
                    }
                    : null,
                PaymentSettings = new StripeSdk.SubscriptionPaymentSettingsOptions
                {
                    SaveDefaultPaymentMethod = "on_subscription",
                },
                Discounts = request.CouponIds.Select(id => new StripeSdk.SubscriptionDiscountOptions { Coupon = id }).ToList(),
                Metadata = Metadata(request.TenantId),
                // Discounts come back as ids unless expanded: the snapshot needs their coupons.
                Expand = ["discounts"],
            }, Idempotent($"tenant-{request.TenantId:N}-subscription"), ct);
            return StripeEventMapper.ToSnapshot(created, timeProvider.GetUtcNow());
        });

    public Task<Result<string>> AddIntegrationAddonAsync(Guid tenantId, string subscriptionId, string priceId,
        Guid requestId, CancellationToken ct = default) =>
        CallAsync("subscription_item.create", async () =>
        {
            var item = await Stripe.SubscriptionItems.CreateAsync(new StripeSdk.SubscriptionItemCreateOptions
            {
                Subscription = subscriptionId,
                Price = priceId,
                ProrationBehavior = "create_prorations",
                Metadata = Metadata(tenantId),
            }, Idempotent($"addon-{requestId:N}"), ct);
            return item.Id;
        });

    public async Task<Result> RemoveIntegrationAddonAsync(string subscriptionItemId, CancellationToken ct = default)
    {
        var result = await CallAsync("subscription_item.delete", async () =>
        {
            await Stripe.SubscriptionItems.DeleteAsync(subscriptionItemId,
                new StripeSdk.SubscriptionItemDeleteOptions { ProrationBehavior = "create_prorations" },
                cancellationToken: ct);
            return true;
        }, alreadyDoneOnMissing: true);
        return result.IsSuccess ? Result.Success() : Result.Failure(result.Error);
    }

    public async Task<Result> ApplyCouponAsync(string subscriptionId, IReadOnlyList<string> couponIds,
        CancellationToken ct = default)
    {
        var result = await CallAsync("subscription.discounts", async () =>
        {
            await Stripe.Subscriptions.UpdateAsync(subscriptionId, new StripeSdk.SubscriptionUpdateOptions
            {
                // The whole set: replacing the discounts with only the new coupon would drop the lifetime one.
                Discounts = couponIds.Select(id => new StripeSdk.SubscriptionDiscountOptions { Coupon = id }).ToList(),
            }, cancellationToken: ct);
            return true;
        });
        return result.IsSuccess ? Result.Success() : Result.Failure(result.Error);
    }

    public Task<Result<string>> CreateCouponAsync(CouponDefinition coupon, CancellationToken ct = default) =>
        CallAsync("coupon.create", async () =>
        {
            var created = await Stripe.Coupons.CreateAsync(new StripeSdk.CouponCreateOptions
            {
                Name = coupon.Name,
                PercentOff = coupon.PercentOff,
                AmountOff = coupon.AmountOffInCents,
                Currency = coupon.AmountOffInCents is null ? null : coupon.Currency,
                Duration = coupon.Duration switch
                {
                    CouponDuration.Once => "once",
                    CouponDuration.Repeating => "repeating",
                    _ => "forever",
                },
                DurationInMonths = coupon.DurationInMonths,
                Metadata = new Dictionary<string, string> { ["coupon_code"] = coupon.Code },
            }, Idempotent($"coupon-{coupon.CouponId:N}"), ct);
            return created.Id;
        });

    public Task<Result<string>> CreatePortalSessionAsync(string customerId, string returnUrl, CancellationToken ct = default) =>
        CallAsync("portal.create", async () =>
        {
            var session = await Stripe.BillingPortal.Sessions.CreateAsync(new StripeSdk.BillingPortal.SessionCreateOptions
            {
                Customer = customerId,
                ReturnUrl = returnUrl,
            }, cancellationToken: ct);
            return session.Url;
        });

    public Task<Result<PaymentMethodSession>> CreatePaymentMethodSessionAsync(Guid tenantId, string customerId,
        string returnUrl, CancellationToken ct = default) =>
        CallAsync("checkout.setup", async () =>
        {
            var session = await Stripe.Checkout.Sessions.CreateAsync(new StripeSdk.Checkout.SessionCreateOptions
            {
                Mode = "setup",
                // Mounted in the app (API 2026-11-18.endive: "embedded_page"; "embedded" in older versions).
                UiMode = "embedded_page",
                // Cards complete in place (the page's onComplete); only redirect-based methods use the return URL.
                RedirectOnCompletion = "if_required",
                ReturnUrl = returnUrl,
                Customer = customerId,
                Currency = BillingMoney.DefaultCurrency,
                Locale = "pt-BR",
                Metadata = Metadata(tenantId),
                SetupIntentData = new StripeSdk.Checkout.SessionSetupIntentDataOptions { Metadata = Metadata(tenantId) },
            }, cancellationToken: ct);
            return new PaymentMethodSession(session.ClientSecret, options.Value.PublishableKey);
        });

    public async Task<Result> UsePaymentMethodAsync(string customerId, string subscriptionId, string setupIntentId,
        CancellationToken ct = default)
    {
        var paymentMethod = await CallAsync("setup_intent.get", async () =>
            (await Stripe.SetupIntents.GetAsync(setupIntentId, cancellationToken: ct)).PaymentMethodId);
        if (paymentMethod.IsFailure)
            return Result.Failure(paymentMethod.Error);
        if (string.IsNullOrEmpty(paymentMethod.Value))
            return Result.Failure(Error.Validation("billing.payment_method_missing", "The setup saved no payment method."));

        var subscription = await CallAsync("payment_method.default", async () =>
        {
            await Stripe.Customers.UpdateAsync(customerId, new StripeSdk.CustomerUpdateOptions
            {
                InvoiceSettings = new StripeSdk.CustomerInvoiceSettingsOptions { DefaultPaymentMethod = paymentMethod.Value },
            }, cancellationToken: ct);
            return await Stripe.Subscriptions.UpdateAsync(subscriptionId, new StripeSdk.SubscriptionUpdateOptions
            {
                DefaultPaymentMethod = paymentMethod.Value,
            }, cancellationToken: ct);
        });
        if (subscription.IsFailure)
            return Result.Failure(subscription.Error);

        if (subscription.Value.LatestInvoiceId is { } invoiceId)
            await PayIfOpenAsync(invoiceId, paymentMethod.Value, ct);

        return Result.Success();
    }

    public async Task<Result<ProviderSubscriptionSnapshot?>> GetSubscriptionAsync(string subscriptionId,
        CancellationToken ct = default)
    {
        var result = await CallAsync("subscription.get", async () =>
        {
            var subscription = await Stripe.Subscriptions.GetAsync(subscriptionId,
                new StripeSdk.SubscriptionGetOptions { Expand = ["discounts"] }, cancellationToken: ct);
            return StripeEventMapper.ToSnapshot(subscription, timeProvider.GetUtcNow());
        });
        return result.IsSuccess
            ? Result<ProviderSubscriptionSnapshot?>.Success(result.Value)
            : Result<ProviderSubscriptionSnapshot?>.Failure(result.Error);
    }

    public async Task<Result<InvoicePaymentSession>> CreateInvoicePaymentAsync(string customerId, string invoiceId,
        CancellationToken ct = default)
    {
        var invoice = await CallAsync("invoice.get", async () =>
            await Stripe.Invoices.GetAsync(invoiceId,
                new StripeSdk.InvoiceGetOptions { Expand = ["confirmation_secret"] }, cancellationToken: ct));
        if (invoice.IsFailure)
            return invoice.Error.Code == "billing.resource_missing" ? NotFound : invoice.Error;

        // Another customer's invoice is reported as missing: never reveal it exists.
        if (invoice.Value.CustomerId != customerId)
            return NotFound;

        if (invoice.Value.Status != "open" || invoice.Value.AmountRemaining <= 0)
            return Error.Validation("invoice.not_open", "The invoice has nothing to pay.");

        // Since API 2025-03-31 the invoice's payment is reached through its confirmation secret.
        if (invoice.Value.ConfirmationSecret?.ClientSecret is not { Length: > 0 } secret)
            return Error.Validation("invoice.not_payable", "The invoice cannot be paid here.");

        return new InvoicePaymentSession(secret, options.Value.PublishableKey, invoice.Value.AmountRemaining,
            invoice.Value.Currency);
    }

    public async Task<Result<ProviderSubscriptionSnapshot?>> SetCancelAtPeriodEndAsync(string subscriptionId, bool cancel,
        CancellationToken ct = default)
    {
        var result = await CallAsync(cancel ? "subscription.cancel" : "subscription.resume", async () =>
        {
            var subscription = await Stripe.Subscriptions.UpdateAsync(subscriptionId, new StripeSdk.SubscriptionUpdateOptions
            {
                CancelAtPeriodEnd = cancel,
                // The snapshot carries the coupon ids: without them the store's discounts would read as ended.
                Expand = ["discounts"],
            }, cancellationToken: ct);
            return StripeEventMapper.ToSnapshot(subscription, timeProvider.GetUtcNow());
        });
        return result.IsSuccess
            ? Result<ProviderSubscriptionSnapshot?>.Success(result.Value)
            : Result<ProviderSubscriptionSnapshot?>.Failure(result.Error);
    }

    private static readonly Error NotFound = Error.NotFound("invoice.not_found", "Invoice not found.");

    /// <summary>
    /// Settles the open invoice with the new payment method. A decline is not an error here: the method is saved,
    /// Smart Retries keep going and <c>invoice.payment_failed</c> reports it.
    /// </summary>
    private async Task PayIfOpenAsync(string invoiceId, string paymentMethodId, CancellationToken ct)
    {
        var paid = await CallAsync("invoice.pay", async () =>
        {
            var invoice = await Stripe.Invoices.GetAsync(invoiceId, cancellationToken: ct);
            if (invoice.Status != "open")
                return false;

            await Stripe.Invoices.PayAsync(invoiceId, new StripeSdk.InvoicePayOptions { PaymentMethod = paymentMethodId },
                Idempotent($"invoice-{invoiceId}-pay-{paymentMethodId}"), ct);
            return true;
        });
        if (paid.IsFailure)
            logger.LogInformation("Open invoice {InvoiceId} not paid with the new payment method: {Error}.",
                invoiceId, paid.Error.Code);
    }

    public Result<BillingWebhookEvent> ParseWebhookEvent(string payload, string? signatureHeader)
    {
        var secret = options.Value.WebhookSecret;
        if (string.IsNullOrEmpty(secret) || string.IsNullOrEmpty(signatureHeader))
            return Error.Unauthorized("billing.webhook_signature_missing", "Missing webhook signature.");

        try
        {
            // Checks the HMAC and the timestamp (replay window). Events of another API version are read anyway:
            // the mapper only touches fields stable across versions.
            var stripeEvent = StripeSdk.EventUtility.ConstructEvent(payload, signatureHeader, secret,
                options.Value.WebhookToleranceSeconds, throwOnApiVersionMismatch: false);
            return StripeEventMapper.ToWebhookEvent(stripeEvent);
        }
        catch (StripeSdk.StripeException ex)
        {
            logger.LogWarning("Stripe webhook rejected: {Reason}.", ex.Message);
            return Error.Unauthorized("billing.webhook_signature_invalid", "Invalid webhook signature.");
        }
    }

    private static StripeSdk.RequestOptions Idempotent(string key) => new() { IdempotencyKey = key };

    private static Dictionary<string, string> Metadata(Guid tenantId) =>
        new() { [StripeEventMapper.TenantMetadataKey] = tenantId.ToString() };

    private async Task<Result<T>> CallAsync<T>(string operation, Func<Task<T>> call, bool alreadyDoneOnMissing = false)
    {
        try
        {
            return await call();
        }
        catch (StripeSdk.StripeException ex) when (alreadyDoneOnMissing && ex.StripeError?.Code == "resource_missing")
        {
            return default(T)!;
        }
        catch (StripeSdk.StripeException ex) when (ex.StripeError?.Type is "invalid_request_error" or "card_error")
        {
            // A request Stripe refuses as such: retrying won't help. The message carries no card data.
            logger.LogWarning("Stripe {Operation} refused: {Code} {Message}.", operation, ex.StripeError?.Code, ex.Message);
            return Error.Validation($"billing.{ex.StripeError?.Code ?? "invalid_request"}", ex.StripeError?.Message ?? ex.Message);
        }
        catch (StripeSdk.StripeException ex)
        {
            logger.LogError(ex, "Stripe {Operation} failed ({Status}).", operation, ex.HttpStatusCode);
            return Unavailable;
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Stripe {Operation} unreachable.", operation);
            return Unavailable;
        }
    }
}
