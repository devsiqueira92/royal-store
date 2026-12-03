using RoyalStore.Application.Sales.Queries.GetSalesList;

namespace RoyalStore.Application.Sales.DTOs;

public record SaleListItemResponse(
    Guid Id,
    string? SellerName,
    decimal Subtotal,
    /// <summary>Manual, loyalty and payment method discounts.</summary>
    decimal DiscountAmount,
    decimal TotalAmount,
    /// <summary>What the store should receive after the payment fees; null on sales made before fees were
    /// recorded.</summary>
    decimal? EstimatedNetAmount,
    string? CustomerName,
    DateTime SoldAt,
    string FulfillmentMode)
{
    public static SaleListItemResponse From(SaleWithNamesProjection p) =>
        new(p.Id, p.SellerName, p.Subtotal, p.DiscountAmount, p.TotalAmount, p.EstimatedNetAmount,
            p.CustomerName, p.SoldAt, p.FulfillmentMode.ToString());
}
