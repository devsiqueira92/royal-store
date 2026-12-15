using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Security;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Customers.Commands.DeactivateCustomer;

public sealed class DeactivateCustomerCommandHandler : IRequestHandler<DeactivateCustomerCommand, Result>
{
    private readonly ICustomerRepository _customerRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISecurityAuditService _auditService;
    private readonly ITenantContext _tenantContext;
    private readonly ICurrentUserService _currentUserService;

    public DeactivateCustomerCommandHandler(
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

    public async Task<Result> Handle(DeactivateCustomerCommand command, CancellationToken cancellationToken)
    {
        var customer = await _customerRepository.GetByIdAsync(command.Id, cancellationToken);
        if (customer is null)
            return Result.Failure(CustomerErrors.NotFound);

        var deactivateResult = customer.Deactivate();
        if (deactivateResult.IsFailure)
            return deactivateResult;

        await _customerRepository.UpdateAsync(customer, cancellationToken);

        // Staged: commits with the deactivation, in the same SaveChanges.
        _auditService.Stage(
            "customer.deactivated",
            _tenantContext.TenantId,
            $"Customer '{customer.Id}' deactivated.",
            _currentUserService.CurrentUserId ?? "unknown");

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
