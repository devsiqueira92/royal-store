using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Abstractions.Billing;

/// <summary>
/// Source of the store's subscription invoices. Built around Stripe's <c>GET /v1/invoices</c>
/// (customer-scoped, newest first); today served by a mock until the Stripe integration lands.
/// </summary>
public interface IInvoiceProvider
{
    Task<Result<IReadOnlyList<ProviderInvoice>>> ListInvoicesAsync(
        Guid tenantId,
        string? externalCustomerId,
        int limit,
        CancellationToken ct = default);
}
