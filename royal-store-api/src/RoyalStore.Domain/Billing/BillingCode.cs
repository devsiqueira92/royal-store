using RoyalStore.Domain.Common;

namespace RoyalStore.Domain.Billing;

public static class BillingMoney
{
    public const string DefaultCurrency = "brl";
}

/// <summary>Validation shared by the billing catalog: codes and provider ids.</summary>
internal static class BillingCode
{
    /// <summary>Upper-case letters, digits, '-' and '_'.</summary>
    public static Result<string> Normalize(string? code, int maxLength, string errorPrefix)
    {
        var normalized = code?.Trim().ToUpperInvariant() ?? string.Empty;
        if (normalized.Length == 0 || normalized.Length > maxLength
            || !normalized.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))
            return Error.Validation($"{errorPrefix}.invalid_code",
                $"Code is required: up to {maxLength} letters, digits, '-' or '_'.");

        return normalized;
    }

    public static Result<string> ProviderId(string? id, string prefix, string errorPrefix)
    {
        var trimmed = id?.Trim() ?? string.Empty;
        if (!trimmed.StartsWith(prefix, StringComparison.Ordinal) || trimmed.Length > SubscriptionPlan.ProviderIdMaxLength)
            return Error.Validation($"{errorPrefix}.invalid_provider_id", $"Stripe id must start with '{prefix}'.");

        return trimmed;
    }
}
