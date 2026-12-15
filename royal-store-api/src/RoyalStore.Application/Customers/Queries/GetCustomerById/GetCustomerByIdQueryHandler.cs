using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Loyalty;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Customers.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Customers.Queries.GetCustomerById;

public sealed class GetCustomerByIdQueryHandler
    : IRequestHandler<GetCustomerByIdQuery, Result<CustomerResponse>>
{
    private readonly ICustomerRepository _customerRepository;
    private readonly ICashbackLedger _cashbackLedger;
    private readonly ITenantContext _tenantContext;

    public GetCustomerByIdQueryHandler(
        ICustomerRepository customerRepository,
        ICashbackLedger cashbackLedger,
        ITenantContext tenantContext)
    {
        _customerRepository = customerRepository;
        _cashbackLedger = cashbackLedger;
        _tenantContext = tenantContext;
    }

    public async Task<Result<CustomerResponse>> Handle(
        GetCustomerByIdQuery request,
        CancellationToken cancellationToken)
    {
        // Returned regardless of IsActive — deactivation removes a customer from listings and
        // checkout selection, not from direct lookup (contracts/customers-api.md). Customer, tier and
        // addresses come untracked in one round trip; the balance adds the ledger's own two.
        var customer = await _customerRepository.GetDetailsAsync(request.Id, cancellationToken);
        if (customer is null)
            return CustomerErrors.NotFound;

        if (customer.LoyaltyTier is not { } tier)
            return CustomerErrors.AssignedTierNotFound;

        var balance = await _cashbackLedger.GetUsableBalanceAsync(_tenantContext.TenantId, customer.Id, cancellationToken);

        var addresses = CustomerAddressResponse.ListFrom(customer.Addresses);

        return CustomerResponse.From(customer, tier, balance, addresses);
    }
}
