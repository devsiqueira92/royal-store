namespace RoyalStore.API.Extensions;

/// <summary>Marks a route a read-only store may still call (see <see cref="Middleware.SubscriptionAccessMiddleware"/>).</summary>
public sealed class AllowWhenReadOnlyMetadata
{
    public static readonly AllowWhenReadOnlyMetadata Instance = new();
}

public static class SubscriptionAccessEndpointExtensions
{
    /// <summary>
    /// The route stays open when the store is read-only for lack of payment: signing in, paying, the account and
    /// its privacy rights (LGPD export and deletion), and reads sent as POST.
    /// </summary>
    public static TBuilder AllowWhenReadOnly<TBuilder>(this TBuilder builder) where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(AllowWhenReadOnlyMetadata.Instance);
}
