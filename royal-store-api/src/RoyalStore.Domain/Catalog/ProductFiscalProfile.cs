namespace RoyalStore.Domain.Catalog;

/// <summary>
/// The fiscal classification actually in force for a product, after applying the
/// <see cref="Product.OverrideTaxProfile"/> precedence rule against its
/// <see cref="TaxProfileTemplate"/>. Produced by <see cref="Product.ResolveFiscalProfile"/>.
/// </summary>
public sealed record ProductFiscalProfile(
    string? Cfop,
    string? IcmsCst,
    string? PisCofinsCst,
    bool IsSelectiveTax)
{
    /// <summary>
    /// The precedence rule: the product's own values when it overrides its template, else the template's. Also
    /// called from read projections that never load the <see cref="Product"/>.
    /// </summary>
    public static ProductFiscalProfile Resolve(
        bool overrideTaxProfile, ProductFiscalProfile own, ProductFiscalProfile template) =>
        overrideTaxProfile ? own : template;
}
