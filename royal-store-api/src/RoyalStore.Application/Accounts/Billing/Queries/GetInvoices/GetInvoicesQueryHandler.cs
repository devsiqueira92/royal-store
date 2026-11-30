using MediatR;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Billing.Queries.GetInvoices;

public sealed class GetInvoicesQueryHandler(
    IInvoiceProvider invoiceProvider,
    IBillingProfileRepository billingProfileRepository,
    ITenantContext tenantContext)
    : IRequestHandler<GetInvoicesQuery, Result<IReadOnlyList<InvoiceResponse>>>
{
    public async Task<Result<IReadOnlyList<InvoiceResponse>>> Handle(
        GetInvoicesQuery request,
        CancellationToken cancellationToken)
    {
        // The provider customer id lives on the billing profile; a store that never filled it in
        // simply has no customer yet, which the provider answers with an empty list.
        var billingProfile = await billingProfileRepository.GetCurrentAsync(cancellationToken);

        var invoices = await invoiceProvider.ListInvoicesAsync(
            tenantContext.TenantId,
            billingProfile?.ExternalCustomerId,
            request.Limit,
            cancellationToken);
        if (invoices.IsFailure)
            return invoices.Error;

        IReadOnlyList<InvoiceResponse> response = invoices.Value
            .OrderByDescending(invoice => invoice.IssuedAt)
            .Select(InvoiceResponse.From)
            .ToList();

        return Result<IReadOnlyList<InvoiceResponse>>.Success(response);
    }
}
