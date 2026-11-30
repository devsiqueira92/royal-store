using RoyalStore.Domain.Billing;

namespace RoyalStore.Application.Abstractions.Billing;

/// <summary>
/// An invoice as the billing provider issued it, already translated to the store's vocabulary.
/// Amounts stay in the provider's minor unit (cents) so no rounding happens before display.
/// </summary>
public sealed record ProviderInvoice(
    string ExternalId,
    string Number,
    InvoiceStatus Status,
    long AmountInCents,
    string Currency,
    DateTimeOffset IssuedAt,
    DateTimeOffset? DueDate,
    string Description,
    string? PdfUrl,
    string? HostedInvoiceUrl);
