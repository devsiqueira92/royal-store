namespace RoyalStore.Domain.Identity;

/// <summary>What the account page's activity history can show. Values mirror the frontend union.</summary>
public enum SecurityEventType
{
    Login = 1,
    FailedLogin = 2,
    PasswordChanged = 3,
    TwoFactorEnabled = 4,
    TwoFactorDisabled = 5,
    NewDevice = 6,
    SessionsEnded = 7,
    AccountDeletionRequested = 8,
}
