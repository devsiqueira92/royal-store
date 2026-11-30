using RoyalStore.Domain.Common;
using RoyalStore.Domain.Primitives;

namespace RoyalStore.Domain.Accounts;

/// <summary>What disappears when the request is executed.</summary>
public enum AccountDeletionScope
{
    /// <summary>Only the requesting user (a manager or seller leaving the store).</summary>
    User = 1,

    /// <summary>The whole store: every user, sale, product and setting of the tenant.</summary>
    Tenant = 2,
}

public enum AccountDeletionStatus
{
    Scheduled = 1,
    Cancelled = 2,
    Completed = 3,
}

/// <summary>
/// "Excluir minha conta" (068). Requesting it locks the account out immediately; the data is erased
/// once <see cref="ScheduledFor"/> passes (30-day grace period).
/// </summary>
/// <remarks>
/// Deliberately not tenant-filtered and not erased by the purge: the worker reads due requests
/// across every tenant, and the row — ids and dates only, no personal data — is the record that the
/// erasure happened.
/// </remarks>
public sealed class AccountDeletionRequest : Entity, IAuditableEntity
{
    public static readonly TimeSpan DefaultGracePeriod = TimeSpan.FromDays(30);

    public Guid TenantId { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public AccountDeletionScope Scope { get; private set; }
    public AccountDeletionStatus Status { get; private set; }
    public DateTimeOffset RequestedAt { get; private set; }
    public DateTimeOffset ScheduledFor { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;

    private AccountDeletionRequest() : base(Guid.NewGuid()) { }

    private AccountDeletionRequest(Guid tenantId, string userId, AccountDeletionScope scope,
        DateTimeOffset now, TimeSpan gracePeriod)
        : base(Guid.NewGuid())
    {
        TenantId = tenantId;
        UserId = userId;
        Scope = scope;
        Status = AccountDeletionStatus.Scheduled;
        RequestedAt = now;
        ScheduledFor = now.Add(gracePeriod);
    }

    public static Result<AccountDeletionRequest> Schedule(Guid tenantId, string userId,
        AccountDeletionScope scope, DateTimeOffset now, TimeSpan gracePeriod)
    {
        if (tenantId == Guid.Empty)
            return Error.Validation("account_deletion.tenant_required", "Tenant identifier is required.");

        if (string.IsNullOrWhiteSpace(userId))
            return Error.Validation("account_deletion.user_required", "User identifier is required.");

        if (!Enum.IsDefined(scope))
            return Error.Validation("account_deletion.invalid_scope", "Deletion scope is invalid.");

        if (gracePeriod < TimeSpan.Zero)
            return Error.Validation("account_deletion.invalid_grace_period", "Grace period cannot be negative.");

        return new AccountDeletionRequest(tenantId, userId, scope, now, gracePeriod);
    }

    public bool IsPending => Status == AccountDeletionStatus.Scheduled;

    public bool IsDueAt(DateTimeOffset now) => IsPending && ScheduledFor <= now;

    /// <summary>Whether this request locks <paramref name="userId"/> out.</summary>
    public bool Blocks(string userId) =>
        IsPending && (Scope == AccountDeletionScope.Tenant || UserId == userId);

    public Result Cancel(DateTimeOffset now)
    {
        if (!IsPending)
            return Result.Failure(Error.Conflict("account_deletion.not_pending", "This deletion is no longer pending."));

        Status = AccountDeletionStatus.Cancelled;
        CancelledAt = now;
        return Result.Success();
    }

    public Result Complete(DateTimeOffset now)
    {
        if (!IsPending)
            return Result.Failure(Error.Conflict("account_deletion.not_pending", "This deletion is no longer pending."));

        if (ScheduledFor > now)
            return Result.Failure(Error.Conflict("account_deletion.not_due", "The grace period has not ended yet."));

        Status = AccountDeletionStatus.Completed;
        CompletedAt = now;
        return Result.Success();
    }
}
