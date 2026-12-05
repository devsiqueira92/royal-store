namespace RoyalStore.Domain.Launch;

/// <summary>
/// What someone agrees to when they leave their contact on the launch page. The date and the <see cref="Version"/> are
/// the proof of what they accepted (LGPD, Art. 8, § 2), so a published text never changes: another text is another
/// version, added at the end.
/// </summary>
public sealed record LaunchTerms(int Version, string Text)
{
    public static IReadOnlyList<LaunchTerms> Published { get; } =
    [
        new(1, "Autorizo a Axius Store a guardar o nome da minha loja e o contato que informei para me avisar do "
            + "lançamento, enviar novidades do produto e apresentar as condições especiais desta inscrição. Posso "
            + "cancelar quando quiser, sem custo, escrevendo para contato@axius-store.com.br."),
    ];

    /// <summary>The only one that can be accepted today.</summary>
    public static LaunchTerms Current => Published[^1];
}
