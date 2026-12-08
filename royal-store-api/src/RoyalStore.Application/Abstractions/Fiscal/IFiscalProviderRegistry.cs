using RoyalStore.Domain.Common;
using RoyalStore.Domain.Fiscal;

namespace RoyalStore.Application.Abstractions.Fiscal;

/// <summary>The A1 certificate (.pfx) as uploaded, and its password. Only in memory, on its way to the provider.</summary>
public sealed record FiscalCertificate(byte[] Content, string Password);

/// <summary>The CSC (Código de Segurança do Contribuinte) and its id, given by the SEFAZ to sign the NFC-e QR code.</summary>
public sealed record NfceCsc(string Code, int TokenId);

/// <summary>What the provider returned: its id for the company and the tokens to issue with.</summary>
public sealed record FiscalProviderLink(string CompanyId, string? ProductionToken, string? HomologationToken,
    DateOnly? CertificateExpiresOn);

/// <summary>Registers (or updates) the store as a company at the fiscal provider (Focus NFe: <c>/v2/empresas</c>).</summary>
public interface IFiscalProviderRegistry
{
    /// <param name="certificate">Null keeps the certificate the provider already has.</param>
    /// <param name="csc">Null keeps the CSC the provider already has.</param>
    Task<Result<FiscalProviderLink>> RegisterAsync(FiscalIssuer issuer, FiscalCertificate? certificate, NfceCsc? csc,
        CancellationToken ct);
}
