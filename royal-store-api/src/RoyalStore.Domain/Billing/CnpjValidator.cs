namespace RoyalStore.Domain.Billing;

public static class CnpjValidator
{
    public const int Length = 14;

    public static string Normalize(string cnpj) =>
        new string(cnpj.Where(char.IsAsciiDigit).ToArray());

    public static bool IsValid(string cnpj)
    {
        cnpj = Normalize(cnpj);

        if (cnpj.Length != Length || cnpj.All(c => c == cnpj[0]))
            return false;

        int[] weights1 = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
        int[] weights2 = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

        return CheckDigit(cnpj, weights1) == cnpj[12] - '0'
            && CheckDigit(cnpj, weights2) == cnpj[13] - '0';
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
