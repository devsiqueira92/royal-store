using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Security;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Customers.Commands.ReactivateCustomer;

public sealed class ReactivateCustomerCommandHandler : IRequestHandler<ReactivateCustomerCommand, Result>
{
    private readonly ICustomerRepository _customerRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISecurityAuditService _auditService;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUserService;

    public ReactivateCustomerCommandHandler(
        ICustomerRepository customerRepository,
        IUnitOfWork unitOfWork,
        ISecurityAuditService auditService,
        ITenantContext tenantContext,
        ICurrentUserService currentUserService)
    {
        _customerRepository = customerRepository;
        _unitOfWork = unitOfWork;
        _auditService = auditService;
        _tenantContext = tenantContext;
        _currentUserService = currentUserService;
    }

    public async Task<Result> Handle(ReactivateCustomerCommand command, CancellationToken cancellationToken)
    {
        var customer = await _customerRepository.GetByIdAsync(command.Id, cancellationToken);
        if (customer is null)
            return Result.Failure(CustomerErrors.NotFound);

        var reactivateResult = customer.Reactivate();
        if (reactivateResult.IsFailure)
            return reactivateResult;

        await _customerRepository.UpdateAsync(customer, cancellationToken);

        // Staged: commits with the reactivation, in the same SaveChanges.
        _auditService.Stage(
            "customer.reactivated",
            _tenantContext.TenantId,
            $"Customer '{customer.Id}' reactivated.",
            _currentUserService.CurrentUserId ?? "unknown");

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
