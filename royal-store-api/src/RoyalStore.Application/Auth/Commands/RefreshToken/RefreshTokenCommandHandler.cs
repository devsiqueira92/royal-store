using MediatR;
using RoyalStore.Application.Abstractions.Authentication;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Auth.Services;
using RoyalStore.Application.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Const;
using RoyalStore.Domain.Permissions;

namespace RoyalStore.Application.Auth.Commands.RefreshToken;

public sealed class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, Result<TokenResponse>>
{
    private readonly IIdentityService _identityService;
    private readonly ITokenService _tokenService;
    private readonly IProfileRepository _profileRepository;
    private readonly IPermissionGrantRepository _permissionGrantRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUserSessionRepository _sessionRepository;
    private readonly IAccountDeletionRequestRepository _deletionRequestRepository;
    private readonly SessionTracker _sessionTracker;
    private readonly IUnitOfWork _unitOfWork;

    public RefreshTokenCommandHandler(
        IIdentityService identityService,
        ITokenService tokenService,
        IProfileRepository profileRepository,
        IPermissionGrantRepository permissionGrantRepository,
        ICurrentUserService currentUserService,
        IUserSessionRepository sessionRepository,
        IAccountDeletionRequestRepository deletionRequestRepository,
        SessionTracker sessionTracker,
        IUnitOfWork unitOfWork)
    {
        _identityService = identityService;
        _tokenService = tokenService;
        _profileRepository = profileRepository;
        _permissionGrantRepository = permissionGrantRepository;
        _currentUserService = currentUserService;
        _sessionRepository = sessionRepository;
        _deletionRequestRepository = deletionRequestRepository;
        _sessionTracker = sessionTracker;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<TokenResponse>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.CurrentUserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Error.Unauthorized("auth.unauthenticated", "Not authenticated.");

        var user = await _identityService.FindByIdAsync(userId);
        if (user is null)
            return Error.Unauthorized("auth.unauthenticated", "Not authenticated.");

        var pendingDeletion = await _deletionRequestRepository.GetPendingBlockingAsync(
            user.Id, user.TenantId, cancellationToken);
        if (pendingDeletion is not null)
            return Error.Unauthorized("auth.account_pending_deletion",
                "This account is scheduled for deletion and can no longer sign in.");

        // Tokens issued before sessions existed carry no sid: they refresh as before, sessionless,
        // until the user signs in again.
        var session = _currentUserService.SessionId is { } sessionId
            ? await _sessionRepository.GetByIdAsync(sessionId, cancellationToken)
            : null;

        if (session is not null && (session.IsRevoked || session.UserId != user.Id))
            return Error.Unauthorized("session.revoked", "This session has been ended.");

        var roles = await _identityService.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? string.Empty;

        var profile = await _profileRepository.GetByUserIdAsync(user.Id, cancellationToken);

        var onboardingCompleted = role != Role.Seller || profile?.IsComplete is true;
        var isProfileComplete = profile?.IsComplete is true;

        var grants = await _permissionGrantRepository.GetPermissionsByUserIdAsync(user.Id, cancellationToken);
        var permissions = EffectivePermissions.For(role, grants)
            .Select(PermissionCatalog.NameOf)
            .ToArray();

        var token = _tokenService.GenerateToken(
            user, role, onboardingCompleted, isProfileComplete, permissions, session?.Id);

        if (session is not null)
        {
            var extend = _sessionTracker.Extend(session, token);
            if (extend.IsFailure)
                return extend.Error;

            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return token;
    }
}
