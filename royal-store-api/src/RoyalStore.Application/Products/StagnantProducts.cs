namespace RoyalStore.Application.Products;

/// <summary>
/// "Stagnant": an active, stock-tracked product with units on hand, created before the window and not sold
/// in it. One rule for the products list filter, its summary count and the dashboard card.
/// </summary>
public static class StagnantProducts
{
    public const int DefaultDays = 30;

    public static DateTime Since(DateTime utcNow, int days = DefaultDays) => utcNow.AddDays(-days);
}
