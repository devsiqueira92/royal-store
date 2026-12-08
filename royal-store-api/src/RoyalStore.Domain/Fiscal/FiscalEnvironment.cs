namespace RoyalStore.Domain.Fiscal;

/// <summary>Where a store's fiscal documents go: SEFAZ test (no legal value) or production.</summary>
public enum FiscalEnvironment
{
    Homologation = 1,
    Production = 2,
}
