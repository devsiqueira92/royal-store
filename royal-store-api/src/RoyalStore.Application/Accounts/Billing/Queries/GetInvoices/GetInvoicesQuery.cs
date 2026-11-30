using MediatR;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Billing.Queries.GetInvoices;

/// <summary>Subscription tab — the store's subscription invoices, newest first, from the billing provider.</summary>
public sealed record GetInvoicesQuery(int Limit = GetInvoicesQuery.DefaultLimit)
    : IRequest<Result<IReadOnlyList<InvoiceResponse>>>
{
    public const int DefaultLimit = 24;

    /// <summary>Stripe's own page-size ceiling for <c>GET /v1/invoices</c>.</summary>
    public const int MaxLimit = 100;
}
