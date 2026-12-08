using System.Globalization;

namespace RoyalStore.Infrastructure.Email;

/// <summary>Wording of each email the app sends, in Portuguese like the app's default language.</summary>
internal static class EmailTemplates
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public static EmailContent EmailVerification(string verificationUrl) => new(
        Subject: $"Confirme seu email na {EmailLayout.BrandName}",
        Preheader: "Falta só um passo para começar a usar sua loja.",
        Heading: "Boas-vindas! Vamos confirmar seu email",
        Paragraphs:
        [
            $"Que bom ter você na {EmailLayout.BrandName}! Para ativar sua conta e começar a usar sua loja, confirme que este email é seu.",
        ],
        Button: new EmailButton("Confirmar meu email", verificationUrl),
        Notice: new EmailNotice("Não criou uma conta? É só ignorar este email: nenhuma conta será ativada sem a confirmação."));

    public static EmailContent PasswordReset(string resetUrl, int expiryMinutes) => new(
        Subject: "Redefina sua senha",
        Preheader: "Recebemos um pedido para redefinir a senha da sua conta.",
        Heading: "Vamos criar uma nova senha",
        Paragraphs:
        [
            "Recebemos um pedido para redefinir a senha da sua conta. Clique no botão abaixo para escolher uma nova.",
        ],
        Button: new EmailButton("Redefinir senha", resetUrl),
        Notice: new EmailNotice(
            $"Por segurança, este link vale por {Duration(expiryMinutes)} e só pode ser usado uma vez. Se não foi você que pediu, ignore este email: sua senha continua a mesma."));

    public static EmailContent AccountDeletionScheduled(DateTimeOffset scheduledFor, bool wholeStore)
    {
        var what = wholeStore
            ? "sua conta e todos os dados da sua loja serão excluídos"
            : "sua conta será excluída";
        return new EmailContent(
            Subject: "Sua solicitação de exclusão foi recebida",
            Preheader: $"A exclusão está agendada para {scheduledFor.ToString("dd/MM/yyyy", PtBr)}.",
            Heading: "Recebemos sua solicitação de exclusão",
            Paragraphs:
            [
                $"Conforme solicitado, {what} de forma permanente. O acesso já foi bloqueado.",
                "Sentiremos sua falta. Obrigado por ter usado a nossa plataforma.",
            ],
            Notice: new EmailNotice(
                $"Exclusão agendada para {scheduledFor.ToString("d 'de' MMMM 'de' yyyy", PtBr)}. Se você não fez esse pedido, fale com o suporte antes dessa data.",
                EmailNoticeTone.Warning),
            Closing: "Até mais,");
    }

    private static string Duration(int minutes) => minutes switch
    {
        < 60 => $"{minutes} minutos",
        60 => "1 hora",
        _ when minutes % 60 == 0 => $"{minutes / 60} horas",
        _ => $"{minutes} minutos",
    };
}
