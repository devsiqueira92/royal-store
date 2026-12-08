namespace RoyalStore.Application.Common;

/// <summary>
/// <c>Features</c>: parts already in the code but not yet released. The UI has the same switches
/// (<c>core/feature-flags/feature-flags.ts</c>): turn both on together. When a feature is released for good, delete
/// its switch and the places that read it.
/// </summary>
public sealed class FeatureOptions
{
    public const string Section = "Features";

    /// <summary>NFC-e issuing: the issuer, the IBS/CBS rules, the fiscal queue and its workers, reissuing, and the
    /// check of the fiscal codes against the official lists. Off: sales are not sent to the provider.</summary>
    public bool Fiscal { get; init; }
}
