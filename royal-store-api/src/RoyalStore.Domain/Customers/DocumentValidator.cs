using RoyalStore.Domain.Common;
using RoyalStore.Domain.Sellers;

namespace RoyalStore.Domain.Customers;

/// <summary>
/// Validates a Brazilian taxpayer document: an 11-digit CPF or a 14-character CNPJ, alphanumeric
/// format included (IN RFB 2.229/2024). CPF validation reuses <see cref="CpfValidator"/>, CNPJ
/// validation <see cref="CnpjValidator"/>.
/// </summary>
public static class DocumentValidator
{
    private const int CpfLength = 11;

    /// <summary>ASCII letters and digits only, upper-cased — a CPF ends up as its 11 digits, a CNPJ
    /// as its 14 characters ("12.abc.345/01de-35" → "12ABC34501DE35").</summary>
    public static string Normalize(string document) => CnpjValidator.Normalize(document);

    public static bool IsValid(string document)
    {
        if (string.IsNullOrWhiteSpace(document))
            return false;

        var normalized = Normalize(document);

        return normalized.Length switch
        {
            // A CPF is digits only: letters are never part of one.
            CpfLength => normalized.All(char.IsAsciiDigit) && CpfValidator.IsValid(normalized),
            CnpjValidator.Length => CnpjValidator.IsValid(normalized),
            _ => false
        };
    }
}
