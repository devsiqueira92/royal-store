namespace RoyalStore.Infrastructure.Fiscal.Focus;

/// <summary>Section <c>Fiscal:Focus</c>. Used when <c>Fiscal:Provider</c> is <c>Focus</c>.</summary>
public sealed class FocusNfeOptions
{
    public const string Section = "Fiscal:Focus";

    public string ProductionUrl { get; init; } = "https://api.focusnfe.com.br";
    public string HomologationUrl { get; init; } = "https://homologacao.focusnfe.com.br";

    /// <summary>The platform's own account token, used only for <c>/v2/empresas</c>. Never a store's token.</summary>
    public string AccountToken { get; init; } = string.Empty;

    /// <summary>Sends the IBS/CBS group (CST, cClassTrib) for Simples Nacional and MEI too. In 2026 they may leave it
    /// out; the normal regime always sends it.</summary>
    public bool SendIbsCbsForSimples { get; init; }

    public int TimeoutSeconds { get; init; } = 60;
}
