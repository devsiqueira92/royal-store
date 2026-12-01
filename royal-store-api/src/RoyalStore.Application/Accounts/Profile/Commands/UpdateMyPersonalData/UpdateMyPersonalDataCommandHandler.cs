using MediatR;
using RoyalStore.Application.Abstractions.Authentication;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Customers;
using ProfileEntity = RoyalStore.Domain.Profiles.Profile;

namespace RoyalStore.Application.Accounts.Profile.Commands.UpdateMyPersonalData;

public sealed class UpdateMyPersonalDataCommandHandler(
    ICurrentUserService currentUserService,
    IIdentityService identityService,
    IProfileRepository profileRepository,
    ITenantContext tenantContext,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateMyPersonalDataCommand, Result<AccountProfileResponse>>
{
    public async Task<Result<AccountProfileResponse>> Handle(
        UpdateMyPersonalDataCommand command,
        CancellationToken cancellationToken)
    {
        var userId = currentUserService.CurrentUserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Error.Unauthorized("auth.not_authenticated", "No authenticated user.");

        var user = await identityService.FindByIdAsync(userId);
        if (user is null)
            return Error.Unauthorized("auth.not_authenticated", "No authenticated user.");

        var profile = await profileRepository.GetByUserIdAsync(userId, cancellationToken);
        if (profile is null)
        {
            // Admins never went through seller onboarding, so they may have no profile row yet.
            var stub = ProfileEntity.CreateStub(tenantContext.TenantId, userId);
            if (stub.IsFailure)
                return stub.Error;

            profile = stub.Value;
            await profileRepository.AddAsync(profile, cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(command.Document))
        {
            var document = DocumentValidator.Normalize(command.Document);
            if (document != profile.Document
                && await profileRepository.ExistsByDocumentAsync(document, profile.Id, cancellationToken))
                return Error.Conflict("profile.document_in_use", "This CPF or CNPJ is already registered in the store.");
        }

        var update = profile.UpdatePersonalData(
            command.FullName,
            command.DisplayName,
            command.Document,
            command.Phone,
            command.BirthDate,
            DateOnly.FromDateTime(DateTime.UtcNow));
        if (update.IsFailure)
            return update.Error;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var roles = await identityService.GetRolesAsync(user);
        return AccountProfileResponse.From(user, profile, roles.FirstOrDefault() ?? string.Empty);
    }
}
