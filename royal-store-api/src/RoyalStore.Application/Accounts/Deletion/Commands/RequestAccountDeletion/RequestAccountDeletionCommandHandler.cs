using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RoyalStore.Application.Abstractions.Authentication;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Email;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Accounts.Common;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Application.Auth.Services;
using RoyalStore.Application.Options;
using RoyalStore.Domain.Accounts;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Const;
using RoyalStore.Domain.Identity;

namespace RoyalStore.Application.Accounts.Deletion.Commands.RequestAccountDeletion;

/// <summary>
/// Schedules the erasure and locks the account out right away: every affected session is revoked
/// (the token check rejects them on the next request) and Login/Refresh refuse while the request is
/// pending. The data itself is erased later by the purge worker.
/// </summary>
public sealed class RequestAccountDeletionCommandHandler(
    ICurrentUserService currentUserService,
    IIdentityService identityService,
    IAccountDeletionRequestRepository deletionRequestRepository,
    IUserSessionRepository sessionRepository,
    SessionTracker sessionTracker,
    IEmailService emailService,
    IUnitOfWork unitOfWork,
    IOptions<AccountDeletionOptions> options,
    ILogger<RequestAccountDeletionCommandHandler> logger)
    : IRequestHandler<RequestAccountDeletionCommand, Result<AccountDeletionResponse>>
{
    public async Task<Result<AccountDeletionResponse>> Handle(
        RequestAccountDeletionCommand command,
        CancellationToken cancellationToken)
    {
        var userId = currentUserService.CurrentUserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Error.Unauthorized("auth.not_authenticated", "No authenticated user.");

        var user = await identityService.FindByIdAsync(userId);
        if (user is null)
            return Error.Unauthorized("auth.not_authenticated", "No authenticated user.");

        if (!await identityService.CheckPasswordAsync(user, command.Password))
            return Error.Validation("account_deletion.invalid_password", "The password is incorrect.");

        if (await deletionRequestRepository.GetPendingBlockingAsync(user.Id, user.TenantId, cancellationToken) is not null)
            return Error.Conflict("account_deletion.already_requested", "A deletion is already scheduled for this account.");

        var roles = await identityService.GetRolesAsync(user);
        var scope = roles.Contains(Role.Admin) ? AccountDeletionScope.Tenant : AccountDeletionScope.User;
        var now = DateTimeOffset.UtcNow;

        var request = AccountDeletionRequest.Schedule(
            user.TenantId, user.Id, scope, now, TimeSpan.FromDays(options.Value.GracePeriodDays));
        if (request.IsFailure)
            return request.Error;

        await deletionRequestRepository.AddAsync(request.Value, cancellationToken);

        // Whole store: the team loses access too, so every session of the tenant ends now.
        var sessions = scope == AccountDeletionScope.Tenant
            ? await sessionRepository.GetActiveInTenantAsync(now, cancellationToken)
            : await sessionRepository.GetActiveByUserAsync(user.Id, now, cancellationToken);
        foreach (var session in sessions)
            session.Revoke(now);

        await sessionTracker.RecordAsync(user.TenantId, user.Id, SecurityEventType.AccountDeletionRequested, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Account deletion {DeletionRequestId} scheduled by user {UserId} for tenant {TenantId}: scope {Scope}, purge on {ScheduledFor}, {RevokedSessions} session(s) revoked.",
            request.Value.Id, user.Id, user.TenantId, scope, request.Value.ScheduledFor, sessions.Count);

        if (!string.IsNullOrWhiteSpace(user.Email))
            await emailService.SendAccountDeletionScheduledAsync(
                user.Email, request.Value.ScheduledFor, scope == AccountDeletionScope.Tenant, cancellationToken);

        return new AccountDeletionResponse(request.Value.ScheduledFor, ApiNames.Of(scope));
    }
}
