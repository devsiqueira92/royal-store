using RoyalStore.Infrastructure.Email;

namespace RoyalStore.Infrastructure.Tests.Notifications;

/// <summary>The shared email layout: brand, button with its fallback link, plain-text part, and no markup injection.</summary>
public sealed class EmailLayoutTests
{
    private const string Site = "https://axius-store.com.br/";

    [Fact]
    public void Verification_email_has_the_logo_the_button_and_the_link_in_both_parts()
    {
        const string url = "https://axius-store.com.br/auth/verify-email?userId=1&token=a%2Bb";

        var email = EmailLayout.Render(EmailTemplates.EmailVerification(url), Site);

        Assert.Contains($"src=\"cid:{EmailLayout.LogoContentId}\"", email.Html);
        Assert.Equal([0x89, (byte)'P', (byte)'N', (byte)'G'], EmailLayout.Logo[..4]);
        Assert.Contains("Confirmar meu email", email.Html);
        Assert.Equal(2, CountOf(email.Html, "href=\"https://axius-store.com.br/auth/verify-email?userId=1&amp;token=a%2Bb\""));
        Assert.Contains($"Confirmar meu email: {url}", email.Text);
        Assert.DoesNotContain("<", email.Text);
    }

    [Fact]
    public void Text_is_encoded_so_it_never_becomes_markup()
    {
        var content = new EmailContent("Assunto", "Prévia", "<b>Título</b>", ["<script>alert(1)</script>"]);

        var email = EmailLayout.Render(content, Site);

        Assert.DoesNotContain("<script>", email.Html);
        Assert.Contains("&lt;script&gt;", email.Html);
        Assert.Contains("&lt;b&gt;", email.Html);
    }

    [Theory]
    [InlineData(true, "sua conta e todos os dados da sua loja serão excluídos")]
    [InlineData(false, "sua conta será excluída")]
    public void Deletion_email_names_what_goes_and_when(bool wholeStore, string what)
    {
        var email = EmailLayout.Render(
            EmailTemplates.AccountDeletionScheduled(new DateTimeOffset(2027, 1, 15, 0, 0, 0, TimeSpan.Zero), wholeStore), Site);

        Assert.Contains(what, email.Text);
        Assert.Contains("15 de janeiro de 2027", email.Text);
    }

    [Theory]
    [InlineData(30, "30 minutos")]
    [InlineData(60, "1 hora")]
    [InlineData(120, "2 horas")]
    public void Reset_email_says_how_long_the_link_lasts(int minutes, string duration)
    {
        var email = EmailLayout.Render(EmailTemplates.PasswordReset("https://x.test/r", minutes), Site);

        Assert.Contains($"este link vale por {duration}", email.Text);
    }

    private static int CountOf(string text, string value) => text.Split(value).Length - 1;
}
