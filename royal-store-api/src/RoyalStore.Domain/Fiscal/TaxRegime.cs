namespace RoyalStore.Domain.Fiscal;

/// <summary>Código de Regime Tributário (CRT) of the issuing store. Values are the SEFAZ codes, which Focus NFe
/// also uses as <c>regime_tributario</c>.</summary>
public enum TaxRegime
{
    SimplesNacional = 1,

    /// <summary>Simples Nacional over the sub-limit of gross revenue.</summary>
    SimplesNacionalExcessoSublimite = 2,

    Normal = 3,

    /// <summary>Microempreendedor Individual. Uses the CSOSN table, as the Simples Nacional does.</summary>
    Mei = 4,
}

public static class TaxRegimeExtensions
{
    /// <summary>Whether the ICMS situation is a 3-digit CSOSN (Simples Nacional and MEI) rather than a 2-digit CST.</summary>
    public static bool UsesCsosn(this TaxRegime regime) => regime != TaxRegime.Normal;
}
