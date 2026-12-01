using MediatR;
using RoyalStore.Application.Abstractions.Authentication;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Auth.Services;
using RoyalStore.Application.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Const;
using RoyalStore.Domain.Identity;
using RoyalStore.Domain.Permissions;

namespace RoyalStore.Application.Tenants.Commands.Login;

public sealed class LoginCommandHandler : IRequestHandler<LoginCommand, Result<TokenResponse>>
{
    private readonly IIdentityService _identityService;
    private readonly ITokenService _tokenService;
    private readonly IProfileRepository _profileRepository;
    private readonly IPermissionGrantRepository _permissionGrantRepository;
    private readonly IAccountDeletionRequestRepository _deletionRequestRepository;
    private readonly SessionTracker _sessionTracker;
    private readonly IUnitOfWork _unitOfWork;

    public LoginCommandHandler(
        IIdentityService identityService,
        ITokenService tokenService,
        IProfileRepository profileRepository,
        IPermissionGrantRepository permissionGrantRepository,
        IAccountDeletionRequestRepository deletionRequestRepository,
        SessionTracker sessionTracker,
        IUnitOfWork unitOfWork)
    {
        _identityService = identityService;
        _tokenService = tokenService;
        _profileRepository = profileRepository;
        _permissionGrantRepository = permissionGrantRepository;
        _deletionRequestRepository = deletionRequestRepository;
        _sessionTracker = sessionTracker;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<TokenResponse>> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        var user = await _identityService.FindByEmailAsync(command.Identifier)
                   ?? await _identityService.FindByNameAsync(command.Identifier);
        if (user is null)
            return Error.Unauthorized("auth.invalid_credentials", "Invalid credentials.");

        var check = await _identityService.CheckPasswordForSignInAsync(user, command.Password);
        if (check != PasswordCheckResult.Succeeded)
        {
            // Only known accounts get a log line: there is no one to show it to otherwise.
            await _sessionTracker.RecordAsync(user.TenantId, user.Id, SecurityEventType.FailedLogin, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return check == PasswordCheckResult.LockedOut
                ? Error.RateLimit("auth.account_locked",
                    "Too many failed sign-in attempts. Try again in a few minutes.")
                : Error.Unauthorized("auth.invalid_credentials", "Invalid credentials.");
        }

        var roles = await _identityService.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? string.Empty;

        // Seller accounts are provisioned without an email and authenticate by
        // username; the confirmed-email gate does not apply to them.
        if (role != Role.Seller && !user.EmailConfirmed)
            return Error.Unauthorized("auth.email_not_verified",
                "Please verify your email before logging in.");

        // A pending deletion locks the account out for the whole grace period (068).
        var pendingDeletion = await _deletionRequestRepository.GetPendingBlockingAsync(
            user.Id, user.TenantId, cancellationToken);
        if (pendingDeletion is not null)
            return Error.Unauthorized("auth.account_pending_deletion",
                "This account is scheduled for deletion and can no longer sign in.");

        var profile = await _profileRepository.GetByUserIdAsync(user.Id, cancellationToken);

        var onboardingCompleted = role != Role.Seller || profile?.IsComplete is true;
        var isProfileComplete = profile?.IsComplete is true;

        var grants = await _permissionGrantRepository.GetPermissionsByUserIdAsync(user.Id, cancellationToken);
        var permissions = EffectivePermissions.For(role, grants)
            .Select(PermissionCatalog.NameOf)
            .ToArray();

        var session = await _sessionTracker.StartAsync(user, cancellationToken);
        if (session.IsFailure)
            return session.Error;

        var token = _tokenService.GenerateToken(
            user, role, onboardingCompleted, isProfileComplete, permissions, session.Value.Id);

        var extend = _sessionTracker.Extend(session.Value, token);
        if (extend.IsFailure)
            return extend.Error;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return token;
    }
}
