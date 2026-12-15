using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Loyalty;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Customers.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Customers.Queries.GetCustomers;

public sealed class GetCustomersQueryHandler
    : IRequestHandler<GetCustomersQuery, Result<IReadOnlyList<CustomerResponse>>>
{
    private readonly ICustomerRepository _customerRepository;
    private readonly ICashbackLedger _cashbackLedger;
    private readonly ITenantContext _tenantContext;

    public GetCustomersQueryHandler(
        ICustomerRepository customerRepository,
        ICashbackLedger cashbackLedger,
        ITenantContext tenantContext)
    {
        _customerRepository = customerRepository;
        _cashbackLedger = cashbackLedger;
        _tenantContext = tenantContext;
    }

    public async Task<Result<IReadOnlyList<CustomerResponse>>> Handle(
        GetCustomersQuery request,
        CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId;

        // Active customers only (FR-006) — unpaginated (research.md Decision 10; single-store customer
        // bases don't warrant it). Customers come untracked with their tier joined in, and every cashback
        // balance is resolved in one batch — three queries total, regardless of how many customers there are.
        var customers = await _customerRepository.GetAllAsync(includeInactive: false, cancellationToken);
        var balances = await _cashbackLedger.GetUsableBalancesAsync(
            tenantId, customers.Select(c => c.Id).ToArray(), cancellationToken);

        var responses = new List<CustomerResponse>(customers.Count);
        foreach (var customer in customers)
        {
            if (customer.LoyaltyTier is not { } tier)
                continue;

            // No key: the customer has no cashback history.
            responses.Add(CustomerResponse.From(customer, tier, balances.GetValueOrDefault(customer.Id)));
        }

        return Result<IReadOnlyList<CustomerResponse>>.Success(responses);
    }
}
