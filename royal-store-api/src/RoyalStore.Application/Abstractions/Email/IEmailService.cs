namespace RoyalStore.Application.Abstractions.Email;

public interface IEmailService
{
    Task SendEmailVerificationAsync(
        string toEmail,
        string userId,
        string encodedToken,
        CancellationToken cancellationToken = default);

    Task SendPasswordResetAsync(
        string toEmail,
        string resetUrl,
        CancellationToken cancellationToken = default);

    /// <summary>Confirms a deletion request and tells the user when the data will be erased.</summary>
    Task SendAccountDeletionScheduledAsync(
        string toEmail,
        DateTimeOffset scheduledFor,
        bool wholeStore,
        CancellationToken cancellationToken = default);
}
