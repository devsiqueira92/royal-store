using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Fiscal;

public static class FiscalErrors
{
    /// <summary>The store has not contracted the NF-e/NFC-e issuing module (or it was removed).</summary>
    public static readonly Error ModuleInactive = Error.Forbidden(
        "fiscal.module_inactive", "The fiscal issuing module is not active on the store's subscription.");
}
