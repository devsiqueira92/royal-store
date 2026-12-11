namespace RoyalStore.Domain.Tenants;

/// <summary>
/// What the store owner agrees to when joining the beta (sign-up). The date and the <see cref="Version"/> are the
/// proof of what was accepted (LGPD, Art. 8, § 2), so a published text never changes: another text is another
/// version, added at the end. The sign-up screen shows the text served from here.
/// </summary>
public sealed record ContactConsentTerms(int Version, string Text)
{
    public static IReadOnlyList<ContactConsentTerms> Published { get; } =
    [
        new(1, "Autorizo a Axius Store a usar os dados informados no cadastro e no uso do sistema para avaliar e "
            + "melhorar a plataforma durante a fase beta, e a entrar em contato comigo por e-mail e WhatsApp para "
            + "pedir feedback, avisar de novidades e apresentar condições comerciais. Posso revogar esta autorização "
            + "quando quiser, sem custo, escrevendo para contato@axiusstore.com."),
    ];

    /// <summary>The only one that can be accepted today.</summary>
    public static ContactConsentTerms Current => Published[^1];
}
