using RoyalStore.Domain.Purchases;

namespace RoyalStore.Application.Purchases.DTOs;

/// <summary>The names a purchase status takes on the wire, as the expense statuses do.</summary>
public static class PurchaseStatusNames
{
    public const string Draft = "draft";
    public const string Received = "received";
    public const string Cancelled = "cancelled";

    public static string ToName(PurchaseStatus status) => status switch
    {
        PurchaseStatus.Draft => Draft,
        PurchaseStatus.Received => Received,
        PurchaseStatus.Cancelled => Cancelled,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };

    public static PurchaseStatus? TryParse(string? name) => name?.Trim().ToLowerInvariant() switch
    {
        Draft => PurchaseStatus.Draft,
        Received => PurchaseStatus.Received,
        Cancelled => PurchaseStatus.Cancelled,
        _ => null,
    };
}
