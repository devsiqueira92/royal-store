using System.Text.Json;
using RoyalStore.Domain.Const;

namespace RoyalStore.Application.Accounts.Common;

/// <summary>
/// Enum ↔ wire-string mapping for the account endpoints. The frontend unions are camelCase strings
/// ("failedLogin", "dark"), while the API's default JSON writes enums as numbers.
/// </summary>
internal static class ApiNames
{
    public static string Of<TEnum>(TEnum value) where TEnum : struct, Enum =>
        JsonNamingPolicy.CamelCase.ConvertName(value.ToString());

    /// <summary>Accepts only the enum's names (any case), never its numeric values.</summary>
    public static bool TryParse<TEnum>(string? value, out TEnum result) where TEnum : struct, Enum
    {
        result = default;
        if (string.IsNullOrWhiteSpace(value) || value.Any(char.IsDigit))
            return false;

        return Enum.TryParse(value.Trim(), ignoreCase: true, out result) && Enum.IsDefined(result);
    }

    public static bool IsName<TEnum>(string? value) where TEnum : struct, Enum => TryParse<TEnum>(value, out _);

    /// <summary>Identity role → the frontend's CompanyRole.</summary>
    public static string RoleOf(string role) => role switch
    {
        Role.Admin or Role.SuperAdmin => "admin",
        Role.Manager => "manager",
        _ => "seller",
    };
}
