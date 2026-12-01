namespace RoyalStore.Application.Abstractions.Authentication;

/// <summary>Outcome of a sign-in password check that honours account lockout.</summary>
public enum PasswordCheckResult
{
    Succeeded,
    Failed,
    /// <summary>Too many failed attempts: refused even with the right password until the lockout ends.</summary>
    LockedOut,
}
