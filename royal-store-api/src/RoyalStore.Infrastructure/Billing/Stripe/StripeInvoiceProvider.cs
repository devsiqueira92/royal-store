using Microsoft.Extensions.Logging;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Domain.Common;
using StripeSdk = Stripe;

namespace RoyalStore.Infrastructure.Billing.Stripe;

/// <summary>
/// The store's subscription invoices, read from Stripe (<c>GET /v1/invoices?customer=…</c>, newest first).
/// Drafts are left out: Stripe can still change them, and they cannot be paid yet.
/// </summary>
internal sealed class StripeInvoiceProvider(StripeSdk.StripeClient client, ILogger<StripeInvoiceProvider> logger)
    : IInvoiceProvider
{
    private static readonly Error Unavailable =
        Error.Unexpected("billing.provider_unavailable", "The billing provider could not complete the request.");

    public async Task<Result<IReadOnlyList<ProviderInvoice>>> ListInvoicesAsync(
        Guid tenantId,
        string? externalCustomerId,
        int limit,
        CancellationToken ct = default)
    {
        // No provider customer yet: the store was never billed.
        if (string.IsNullOrEmpty(externalCustomerId))
            return Result<IReadOnlyList<ProviderInvoice>>.Success([]);

        try
        {
            var page = await client.V1.Invoices.ListAsync(new StripeSdk.InvoiceListOptions
            {
                Customer = externalCustomerId,
                Limit = limit,
            }, cancellationToken: ct);

            IReadOnlyList<ProviderInvoice> invoices = [.. page.Data
                .Where(invoice => invoice.Status != "draft")
                .Select(ToProviderInvoice)];
            return Result<IReadOnlyList<ProviderInvoice>>.Success(invoices);
        }
        catch (Exception ex) when (ex is StripeSdk.StripeException or HttpRequestException)
        {
            logger.LogError(ex, "Stripe invoice list failed for tenant {TenantId}.", tenantId);
            return Unavailable;
        }
    }

    private static ProviderInvoice ToProviderInvoice(StripeSdk.Invoice invoice) =>
        new(
            invoice.Id,
            invoice.Number ?? invoice.Id,
            StripeInvoiceProviderMock.MapStatus(invoice.Status),
            // What is still owed on an open invoice; what was charged otherwise.
            invoice.Status == "open" ? invoice.AmountRemaining : invoice.AmountDue,
            invoice.Currency,
            Utc(invoice.Created),
            invoice.DueDate is { } due ? Utc(due) : null,
            invoice.Description ?? invoice.Lines?.Data.FirstOrDefault()?.Description ?? string.Empty,
            invoice.InvoicePdf,
            invoice.HostedInvoiceUrl);

    private static DateTimeOffset Utc(DateTime value) => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
