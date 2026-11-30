
using MediatR;
using Microsoft.Extensions.Logging;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Domain.Billing;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Billing.Commands.SaveBillingProfile;

// TODO: Refactoring to two differents handlers
public sealed class SaveBillingProfileCommandHandler(
    IBillingProfileRepository billingProfileRepository,
    ITenantContext tenantContext,
    IUnitOfWork unitOfWork,
    ILogger<SaveBillingProfileCommandHandler> logger)
    : IRequestHandler<SaveBillingProfileCommand, Result<BillingProfileResponse>>
{
    public async Task<Result<BillingProfileResponse>> Handle(
        SaveBillingProfileCommand command,
        CancellationToken cancellationToken)
    {
        var address = BillingAddress.Create(
            command.Address.ZipCode,
            command.Address.Street,
            command.Address.Number,
            command.Address.Complement,
            command.Address.District,
            command.Address.City,
            command.Address.State);
        if (address.IsFailure)
            return address.Error;

        var profile = await billingProfileRepository.GetCurrentAsync(cancellationToken);
        var created = profile is null;

        if (profile is null)
        {
            var create = BillingProfile.Create(tenantContext.TenantId, command.LegalName, command.Cnpj,
                command.StateRegistration, command.FinanceEmail, address.Value);
            if (create.IsFailure)
                return create.Error;

            profile = create.Value;
            await billingProfileRepository.AddAsync(profile, cancellationToken);
        }
        else
        {
            var update = profile.Update(command.LegalName, command.Cnpj, command.StateRegistration,
                command.FinanceEmail, address.Value);
            if (update.IsFailure)
                return update.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Billing profile {BillingProfileId} {Operation} for tenant {TenantId}.",
            profile.Id, created ? "created" : "updated", tenantContext.TenantId);

        return BillingProfileResponse.From(profile);
    }
}
