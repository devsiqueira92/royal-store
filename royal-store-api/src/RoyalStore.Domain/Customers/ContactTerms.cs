namespace RoyalStore.Domain.Customers;

/// <summary>
/// What a customer agrees to when they accept to be phoned with offers and gifts. The date and the
/// <see cref="Version"/> are the proof of what they accepted, so a published text never changes: another text is
/// another version, added at the end.
/// </summary>
/// <remarks>In Portuguese whatever the language of the screen, because it is read to the customer.</remarks>
public sealed record ContactTerms(int Version, string Text)
{
    public static IReadOnlyList<ContactTerms> Published { get; } =
    [
        new(1, "Aceito receber contato desta loja por telefone, com ofertas e brindes, inclusive no meu aniversário. "
            + "Para isso, a loja usa meu nome, meu telefone e minha data de nascimento. Não preciso aceitar para "
            + "comprar e posso cancelar quando quiser, sem custo, falando com a loja."),
    ];

    /// <summary>The only one that can be accepted today.</summary>
    public static ContactTerms Current => Published[^1];
}
