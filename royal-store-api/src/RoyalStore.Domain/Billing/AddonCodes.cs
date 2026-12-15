namespace RoyalStore.Domain.Billing;

/// <summary>Codes of the integrations the code checks (<see cref="IntegrationAddon.Code"/>).</summary>
public static class AddonCodes
{
    /// <summary>NF-e/NFC-e issuing: without it the store neither issues invoices nor sees the fiscal screens.</summary>
    public const string FiscalIssuing = "FISCAL-NFE";
}
