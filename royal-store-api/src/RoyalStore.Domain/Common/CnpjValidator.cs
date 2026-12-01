namespace RoyalStore.Domain.Common;

/// <summary>
/// CNPJ in the alphanumeric format of the Receita Federal (IN RFB 2.229/2024): 12 letters or digits
/// followed by 2 numeric check digits. Each character counts as its ASCII code minus 48
/// ("0"–"9" → 0–9, "A" → 17 … "Z" → 42) in the usual modulo-11 check digits, so every purely
/// numeric CNPJ is still valid.
/// </summary>
public static class CnpjValidator
{
    public const int Length = 14;

    private const int BaseLength = 12;

    private static readonly int[] FirstWeights = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
    private static readonly int[] SecondWeights = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

    /// <summary>ASCII letters and digits only, upper-cased: "12.abc.345/01de-35" → "12ABC34501DE35".</summary>
    public static string Normalize(string cnpj) =>
        string.Concat(cnpj.Where(char.IsAsciiLetterOrDigit)).ToUpperInvariant();

    public static bool IsValid(string cnpj)
    {
        cnpj = Normalize(cnpj);

        if (cnpj.Length != Length || cnpj.All(c => c == cnpj[0]))
            return false;

        // Letters are allowed in the base only; the check digits stay numeric.
        if (!char.IsAsciiDigit(cnpj[BaseLength]) || !char.IsAsciiDigit(cnpj[BaseLength + 1]))
            return false;

        return CheckDigit(cnpj, FirstWeights) == cnpj[BaseLength] - '0'
            && CheckDigit(cnpj, SecondWeights) == cnpj[BaseLength + 1] - '0';
    }

    private static int CheckDigit(string cnpj, int[] weights)
    {
        var sum = 0;
        for (var i = 0; i < weights.Length; i++)
            sum += (cnpj[i] - '0') * weights[i];

        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}
