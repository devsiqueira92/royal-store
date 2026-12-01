using MediatR;
using RoyalStore.Application.Abstractions.Authentication;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Const;

namespace RoyalStore.Application.Accounts.DataExport.Queries.GetMyDataExport;

public sealed class GetMyDataExportQueryHandler(
    ICurrentUserService currentUserService,
    IIdentityService identityService,
    IProfileRepository profileRepository,
    IUserPreferencesRepository preferencesRepository,
    IUserSessionRepository sessionRepository,
    IUserSecurityEventRepository securityEventRepository,
    IBillingProfileRepository billingProfileRepository,
    IAccountDeletionRequestRepository deletionRequestRepository)
    : IRequestHandler<GetMyDataExportQuery, Result<AccountDataExportResponse>>
{
    public async Task<Result<AccountDataExportResponse>> Handle(
        GetMyDataExportQuery request,
        CancellationToken cancellationToken)
    {
        var userId = currentUserService.CurrentUserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Error.Unauthorized("auth.not_authenticated", "No authenticated user.");

        var user = await identityService.FindByIdAsync(userId);
        if (user is null)
            return Error.Unauthorized("auth.not_authenticated", "No authenticated user.");

        var roles = await identityService.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? string.Empty;

        var profile = await profileRepository.GetByUserIdAsync(userId, cancellationToken);
        var preferences = await preferencesRepository.GetByUserIdAsync(userId, cancellationToken);
        var sessions = await sessionRepository.GetAllByUserAsync(userId, cancellationToken);
        var events = await securityEventRepository.GetAllByUserAsync(userId, cancellationToken);
        var deletionRequests = await deletionRequestRepository.GetByUserAsync(userId, cancellationToken);

        // The store's billing profile names whoever administers it (legal name, finance e-mail):
        // only the admins who can see it on the account page get it in their copy.
        var isAdmin = role is Role.Admin or Role.SuperAdmin;
        var billing = isAdmin ? await billingProfileRepository.GetCurrentAsync(cancellationToken) : null;

        return new AccountDataExportResponse(
            DateTimeOffset.UtcNow,
            AccountProfileResponse.From(user, profile, role),
            preferences is null ? null : PreferencesResponse.From(preferences),
            sessions.Select(SessionExport.From).ToList(),
            events.Select(SecurityEventResponse.From).ToList(),
            billing is null ? null : BillingProfileResponse.From(billing),
            deletionRequests.Select(DeletionRequestExport.From).ToList());
    }
}
