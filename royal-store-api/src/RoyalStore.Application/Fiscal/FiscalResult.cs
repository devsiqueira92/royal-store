namespace RoyalStore.Application.Fiscal;

/// <param name="ExternalId">The document at the provider: the access key (chave) once authorized.</param>
/// <param name="IsDefinitiveFailure">Rejected by the SEFAZ or invalid: retrying the same data fails again.</param>
public record FiscalResult(bool IsSuccess, string? ReceiptPrintUrl, string? ErrorMessage, bool IsDefinitiveFailure,
    string? ExternalId = null)
{
    public static FiscalResult Success(string? receiptPrintUrl, string? externalId = null) =>
        new(true, receiptPrintUrl, null, false, externalId);

    public static FiscalResult Failure(string errorMessage, bool isDefinitive) =>
        new(false, null, errorMessage, isDefinitive);
}
