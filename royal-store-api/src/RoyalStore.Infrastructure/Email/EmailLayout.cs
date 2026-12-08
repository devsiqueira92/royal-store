using System.Net;
using System.Text;

namespace RoyalStore.Infrastructure.Email;

/// <summary>Call to action of an email: a button, with the link also written out for clients that block it.</summary>
internal sealed record EmailButton(string Label, string Url);

internal enum EmailNoticeTone
{
    Info,
    Warning,
}

/// <summary>Highlighted box under the body, for what the reader must not miss (a deadline, a security hint).</summary>
internal sealed record EmailNotice(string Text, EmailNoticeTone Tone = EmailNoticeTone.Info);

/// <summary>What one email says. Every text is plain: the layout encodes it, so user data never becomes markup.</summary>
internal sealed record EmailContent(
    string Subject,
    string Preheader,
    string Heading,
    IReadOnlyList<string> Paragraphs,
    EmailButton? Button = null,
    EmailNotice? Notice = null,
    string? Closing = null);

internal sealed record RenderedEmail(string Subject, string Html, string Text);

/// <summary>
/// Branded layout shared by every email the app sends: logo header, white card, button and footer, in the public
/// site's colours (Obsidiana ink, Esmeralda accent). Table-based with inline styles, since email clients ignore
/// stylesheets and most of CSS layout; the logo is an inline PNG attachment (SVG is blocked by Gmail and Outlook).
/// </summary>
internal static class EmailLayout
{
    public const string BrandName = "Axius Store";
    /// <summary>Content id of the logo, sent inline with each email: a hosted image would not load from a local
    /// address, and clients that block remote images still show an inline one.</summary>
    public const string LogoContentId = "axius-logo";
    public const string LogoFileName = "axius-store.png";

    private static readonly Lazy<byte[]> LogoBytes = new(() =>
    {
        var assembly = typeof(EmailLayout).Assembly;
        var name = assembly.GetManifestResourceNames().Single(n => n.EndsWith(".Email.Assets.logo-symbol.png", StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(name)!;
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    });

    /// <summary>The logo PNG the HTML points to through <see cref="LogoContentId"/>.</summary>
    public static byte[] Logo => LogoBytes.Value;

    private const string Page = "#f4f8f6";
    private const string Surface = "#ffffff";
    private const string Ink = "#101820";
    private const string Ink2 = "#475569";
    private const string Ink3 = "#64748b";
    private const string Border = "#e2e8f0";
    private const string Accent = "#047857";
    private const string AccentSoft = "#059669";
    private const string AccentWash = "#ecfdf5";
    private const string Warn = "#b45309";
    private const string WarnWash = "#fffbeb";
    private const string Font = "-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,Helvetica,Arial,sans-serif";

    public static RenderedEmail Render(EmailContent content, string siteUrl)
    {
        var site = siteUrl.TrimEnd('/');
        return new RenderedEmail(content.Subject, Html(content, site), Text(content, site));
    }

    private static string E(string value) => WebUtility.HtmlEncode(value);

    private static string Html(EmailContent content, string site)
    {
        var body = new StringBuilder();
        foreach (var paragraph in content.Paragraphs)
            body.Append($"""<p style="margin:0 0 16px;font-size:15px;line-height:24px;color:{Ink2};">{E(paragraph)}</p>""");

        if (content.Button is { } button)
        {
            body.Append($"""
                <table role="presentation" cellpadding="0" cellspacing="0" border="0" style="margin:8px 0 24px;">
                  <tr>
                    <td align="center" bgcolor="{Accent}" style="border-radius:10px;">
                      <a href="{E(button.Url)}" target="_blank" style="display:inline-block;padding:14px 28px;font-family:{Font};font-size:15px;font-weight:600;line-height:20px;color:#ffffff;text-decoration:none;border-radius:10px;">{E(button.Label)}</a>
                    </td>
                  </tr>
                </table>
                <p style="margin:0 0 16px;font-size:13px;line-height:20px;color:{Ink3};">Se o botão não funcionar, copie e cole este link no navegador:<br><a href="{E(button.Url)}" target="_blank" style="color:{Accent};word-break:break-all;">{E(button.Url)}</a></p>
                """);
        }

        if (content.Notice is { } notice)
        {
            var (edge, wash) = notice.Tone == EmailNoticeTone.Warning ? (Warn, WarnWash) : (AccentSoft, AccentWash);
            body.Append($"""
                <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin:8px 0 16px;">
                  <tr>
                    <td style="background:{wash};border-left:4px solid {edge};border-radius:8px;padding:14px 16px;font-size:14px;line-height:22px;color:{Ink};">{E(notice.Text)}</td>
                  </tr>
                </table>
                """);
        }

        body.Append($"""<p style="margin:16px 0 0;font-size:15px;line-height:24px;color:{Ink2};">{E(content.Closing ?? "Abraços,")}<br><strong style="color:{Ink};">Equipe {BrandName}</strong></p>""");

        return $"""
            <!DOCTYPE html>
            <html lang="pt-BR">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width,initial-scale=1">
              <meta name="color-scheme" content="light">
              <meta name="supported-color-schemes" content="light">
              <title>{E(content.Subject)}</title>
            </head>
            <body style="margin:0;padding:0;background:{Page};font-family:{Font};-webkit-font-smoothing:antialiased;">
              <div style="display:none;max-height:0;overflow:hidden;opacity:0;color:{Page};">{E(content.Preheader)}</div>
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" bgcolor="{Page}" style="background:{Page};">
                <tr>
                  <td align="center" style="padding:32px 16px;">
                    <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="max-width:560px;">
                      <tr>
                        <td align="center" style="padding:0 0 24px;">
                          <a href="{E(site)}" target="_blank" style="text-decoration:none;">
                            <img src="cid:{LogoContentId}" width="40" height="40" alt="" style="display:inline-block;vertical-align:middle;border:0;">
                            <span style="display:inline-block;vertical-align:middle;margin-left:8px;font-family:{Font};font-size:18px;font-weight:600;letter-spacing:3px;color:{Ink};">AXIUS <span style="color:{AccentSoft};">STORE</span></span>
                          </a>
                        </td>
                      </tr>
                      <tr>
                        <td bgcolor="{Surface}" style="background:{Surface};border:1px solid {Border};border-radius:16px;padding:40px 36px;font-family:{Font};">
                          <h1 style="margin:0 0 20px;font-size:22px;line-height:30px;font-weight:700;color:{Ink};">{E(content.Heading)}</h1>
                          {body}
                        </td>
                      </tr>
                      <tr>
                        <td align="center" style="padding:24px 16px 0;font-family:{Font};font-size:12px;line-height:18px;color:{Ink3};">
                          Você recebeu este email porque tem uma conta na {BrandName}.<br>
                          Este é um envio automático, por favor não responda.<br>
                          <a href="{E(site)}" target="_blank" style="color:{Ink3};text-decoration:underline;">{E(new Uri(site).Host)}</a>
                        </td>
                      </tr>
                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;
    }

    /// <summary>Plain-text part, for clients that do not show HTML and for spam filters that weigh its presence.</summary>
    private static string Text(EmailContent content, string site)
    {
        var text = new StringBuilder();
        text.AppendLine(content.Heading).AppendLine();
        foreach (var paragraph in content.Paragraphs)
            text.AppendLine(paragraph).AppendLine();

        if (content.Button is { } button)
            text.AppendLine($"{button.Label}: {button.Url}").AppendLine();

        if (content.Notice is { } notice)
            text.AppendLine(notice.Text).AppendLine();

        text.AppendLine(content.Closing ?? "Abraços,").AppendLine($"Equipe {BrandName}").AppendLine();
        text.AppendLine("--").Append($"{BrandName} · {site}");
        return text.ToString();
    }
}
