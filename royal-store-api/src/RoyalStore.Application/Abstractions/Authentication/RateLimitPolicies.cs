namespace RoyalStore.Application.Abstractions.Authentication;

/// <summary>Names of the ASP.NET Core rate limiting policies, shared by their registration and the endpoints.</summary>
public static class RateLimitPolicies
{
    /// <summary>Per-IP limit on anonymous credential endpoints (login, register, password reset).</summary>
    public const string AuthCredentials = "auth-credentials";

    /// <summary>Per-IP limit on the public launch page.</summary>
    public const string Launch = "launch";
}
