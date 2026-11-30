using Microsoft.Extensions.Logging;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Domain.Billing;
using RoyalStore.Domain.Common;

namespace RoyalStore.Infrastructure.Billing;

/// <summary>
/// Stand-in for the Stripe invoices integration (068). It builds payloads shaped like Stripe's
/// <c>Invoice</c> object (<see cref="StripeInvoice"/>: ids <c>in_…</c>, amounts in cents, Unix
/// timestamps, <c>draft|open|paid|void|uncollectible</c>) and maps them exactly as the real adapter
/// will, so replacing it means swapping <see cref="FetchAsync"/> for a <c>InvoiceService.ListAsync</c>
/// call from Stripe.net and nothing else.
/// </summary>
internal sealed class StripeInvoiceProviderMock(ILogger<StripeInvoiceProviderMock> logger) : IInvoiceProvider
{
    private const long MonthlyPriceInCents = 14_990;

    public async Task<Result<IReadOnlyList<ProviderInvoice>>> ListInvoicesAsync(
        Guid tenantId,
        string? externalCustomerId,
        int limit,
        CancellationToken ct = default)
    {
        var customerId = externalCustomerId ?? $"cus_mock{tenantId.ToString("N")[..10]}";
        var payload = await FetchAsync(customerId, limit, ct);

        logger.LogInformation(
            "Served {InvoiceCount} mock Stripe invoice(s) for tenant {TenantId}.", payload.Count, tenantId);

        IReadOnlyList<ProviderInvoice> invoices = payload.Select(ToProviderInvoice).ToList();
        return Result<IReadOnlyList<ProviderInvoice>>.Success(invoices);
    }

    /// <summary>Equivalent of <c>GET /v1/invoices?customer=…&amp;limit=…</c> (newest first).</summary>
    private static Task<IReadOnlyList<StripeInvoice>> FetchAsync(string customerId, int limit, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var firstOfThisMonth = new DateTimeOffset(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 12, 0, 0, TimeSpan.Zero);
        var invoices = new List<StripeInvoice>();
        var customerSuffix = customerId.Length > 6 ? customerId[^6..] : customerId;

        for (var i = 0; i < Math.Min(limit, 12); i++)
        {
            var periodStart = firstOfThisMonth.AddMonths(-i);
            var status = i switch
            {
                0 => "open",
                4 => "void",
                _ => "paid",
            };

            var number = $"AXS-{periodStart:yyyyMM}-{i + 1:0000}";
            invoices.Add(new StripeInvoice(
                Id: $"in_mock{customerSuffix}{periodStart:yyyyMM}",
                Object: "invoice",
                Customer: customerId,
                Number: number,
                Status: status,
                Currency: "brl",
                AmountDue: MonthlyPriceInCents,
                AmountPaid: status == "paid" ? MonthlyPriceInCents : 0,
                Created: periodStart.ToUnixTimeSeconds(),
                DueDate: periodStart.AddDays(10).ToUnixTimeSeconds(),
                Description: $"Plano Profissional — {periodStart:MM/yyyy}",
                HostedInvoiceUrl: $"https://invoice.stripe.com/i/mock/{number}",
                InvoicePdf: $"https://pay.stripe.com/invoice/mock/{number}/pdf"));
        }

        return Task.FromResult<IReadOnlyList<StripeInvoice>>(invoices);
    }

    private static ProviderInvoice ToProviderInvoice(StripeInvoice invoice) =>
        new(
            invoice.Id,
            invoice.Number ?? invoice.Id,
            MapStatus(invoice.Status),
            invoice.AmountDue,
            invoice.Currency,
            DateTimeOffset.FromUnixTimeSeconds(invoice.Created),
            invoice.DueDate is { } due ? DateTimeOffset.FromUnixTimeSeconds(due) : null,
            invoice.Description ?? string.Empty,
            invoice.InvoicePdf,
            invoice.HostedInvoiceUrl);

    /// <summary>Stripe invoice lifecycle → the store's three states.</summary>
    internal static InvoiceStatus MapStatus(string stripeStatus) => stripeStatus switch
    {
        "paid" => InvoiceStatus.Paid,
        "void" or "uncollectible" => InvoiceStatus.Cancelled,
        _ => InvoiceStatus.Pending, // draft, open
    };

    /// <summary>The subset of Stripe's Invoice object the store reads (snake_case on the wire).</summary>
    private sealed record StripeInvoice(
        string Id,
        string Object,
        string Customer,
        string? Number,
        string Status,
        string Currency,
        long AmountDue,
        long AmountPaid,
        long Created,
        long? DueDate,
        string? Description,
        string? HostedInvoiceUrl,
        string? InvoicePdf);
}
