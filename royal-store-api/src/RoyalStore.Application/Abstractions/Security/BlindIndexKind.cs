namespace RoyalStore.Application.Abstractions.Security;

/// <summary>How a value is normalized before its blind index is computed.</summary>
public enum BlindIndexKind
{
    /// <summary>Trimmed, Unicode NFC. Case-sensitive.</summary>
    Text = 0,

    /// <summary>Trimmed, Unicode NFC, lower-cased (invariant).</summary>
    Email = 1,

    /// <summary>ASCII digits only — CPF, CNPJ, phone ("123.456.789-09" ≡ "12345678909").</summary>
    Digits = 2,

    /// <summary>ASCII letters and digits, upper-cased — documents that may be alphanumeric, like the
    /// CNPJ ("12.abc.345/01de-35" ≡ "12ABC34501DE35"). A numeric value normalizes exactly as with
    /// <see cref="Digits"/>, so switching a column from it keeps the existing hashes.</summary>
    Alphanumeric = 3,
}
