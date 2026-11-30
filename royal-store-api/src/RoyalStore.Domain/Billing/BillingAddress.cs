using RoyalStore.Domain.Common;

namespace RoyalStore.Domain.Billing;

/// <summary>
/// Address printed on the store's invoices. Unlike a customer's <c>PostalAddress</c>, every field
/// except the complement is required: an invoice cannot be issued without it.
/// </summary>
public sealed record BillingAddress
{
    public const int ZipCodeLength = 8;
    public const int StreetMaxLength = 150;
    public const int NumberMaxLength = 10;
    public const int ComplementMaxLength = 60;
    public const int DistrictMaxLength = 80;
    public const int CityMaxLength = 80;
    public const int StateLength = 2;

    private static readonly HashSet<string> States = new(StringComparer.Ordinal)
    {
        "AC", "AL", "AP", "AM", "BA", "CE", "DF", "ES", "GO", "MA", "MT", "MS", "MG", "PA",
        "PB", "PR", "PE", "PI", "RJ", "RN", "RS", "RO", "RR", "SC", "SP", "SE", "TO"
    };

    public string ZipCode { get; } = string.Empty;
    public string Street { get; } = string.Empty;
    public string Number { get; } = string.Empty;
    public string? Complement { get; }
    public string District { get; } = string.Empty;
    public string City { get; } = string.Empty;
    public string State { get; } = string.Empty;

    private BillingAddress() { }

    private BillingAddress(string zipCode, string street, string number, string? complement,
        string district, string city, string state)
    {
        ZipCode = zipCode;
        Street = street;
        Number = number;
        Complement = complement;
        District = district;
        City = city;
        State = state;
    }

    public static Result<BillingAddress> Create(string? zipCode, string? street, string? number,
        string? complement, string? district, string? city, string? state)
    {
        var normalizedZip = string.Concat((zipCode ?? string.Empty).Where(char.IsAsciiDigit));
        if (normalizedZip.Length != ZipCodeLength)
            return Error.Validation("billing.address_zip_code_invalid", $"Zip code must have exactly {ZipCodeLength} digits.");

        var normalizedState = state?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!States.Contains(normalizedState))
            return Error.Validation("billing.address_state_invalid", "State must be a valid Brazilian state code (e.g., SP).");

        var required = Required(street, "street", StreetMaxLength);
        if (required.IsFailure) return required.Error;
        var normalizedStreet = required.Value;

        required = Required(number, "number", NumberMaxLength);
        if (required.IsFailure) return required.Error;
        var normalizedNumber = required.Value;

        required = Required(district, "district", DistrictMaxLength);
        if (required.IsFailure) return required.Error;
        var normalizedDistrict = required.Value;

        required = Required(city, "city", CityMaxLength);
        if (required.IsFailure) return required.Error;
        var normalizedCity = required.Value;

        var normalizedComplement = string.IsNullOrWhiteSpace(complement) ? null : complement.Trim();
        if (normalizedComplement?.Length > ComplementMaxLength)
            return Error.Validation("billing.address_complement_too_long",
                $"Complement must be at most {ComplementMaxLength} characters.");

        return new BillingAddress(normalizedZip, normalizedStreet, normalizedNumber, normalizedComplement,
            normalizedDistrict, normalizedCity, normalizedState);
    }

    private static Result<string> Required(string? value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Error.Validation($"billing.address_{field}_required", $"Address {field} is required.");

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            return Error.Validation($"billing.address_{field}_too_long",
                $"Address {field} must be at most {maxLength} characters.");

        return trimmed;
    }
}
