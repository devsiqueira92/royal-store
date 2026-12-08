using Microsoft.Extensions.Options;
using Resend;
using RoyalStore.Application.Abstractions.Email;
using RoyalStore.Application.Options;

namespace RoyalStore.Infrastructure.Email;

public sealed class ResendEmailService(
    IResend resend,
    IOptions<ResendOptions> resendOptions,
    IOptions<PasswordResetOptions> passwordResetOptions)
    : IEmailService
{
    private string SiteUrl => passwordResetOptions.Value.ClientAppBaseUrl;

    public Task SendEmailVerificationAsync(
        string toEmail,
        string userId,
        string encodedToken,
        CancellationToken cancellationToken = default)
    {
        var verificationUrl = $"{SiteUrl.TrimEnd('/')}/auth/verify-email?userId={userId}&token={encodedToken}";
        return SendAsync(toEmail, EmailTemplates.EmailVerification(verificationUrl), cancellationToken);
    }

    public Task SendPasswordResetAsync(
        string toEmail,
        string resetUrl,
        CancellationToken cancellationToken = default) =>
        SendAsync(toEmail,
            EmailTemplates.PasswordReset(resetUrl, passwordResetOptions.Value.TokenExpiryMinutes),
            cancellationToken);

    public Task SendAccountDeletionScheduledAsync(
        string toEmail,
        DateTimeOffset scheduledFor,
        bool wholeStore,
        CancellationToken cancellationToken = default) =>
        SendAsync(toEmail, EmailTemplates.AccountDeletionScheduled(scheduledFor, wholeStore), cancellationToken);

    private async Task SendAsync(string toEmail, EmailContent content, CancellationToken cancellationToken)
    {
        var email = EmailLayout.Render(content, SiteUrl);
        var message = new EmailMessage
        {
            From = $"{resendOptions.Value.FromName} <{resendOptions.Value.FromEmail}>",
            To = toEmail,
            Subject = email.Subject,
            HtmlBody = email.Html,
            TextBody = email.Text,
            Attachments =
            [
                new EmailAttachment
                {
                    Filename = EmailLayout.LogoFileName,
                    Content = EmailLayout.Logo,
                    ContentType = "image/png",
                    ContentId = EmailLayout.LogoContentId,
                },
            ],
        };

        await resend.EmailSendAsync(message, cancellationToken);
    }
}
