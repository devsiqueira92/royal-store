using RoyalStore.Domain.Purchases;

namespace RoyalStore.Application.Purchases.DTOs;

public sealed record PurchaseItemResponse(
    Guid Id,
    Guid ProductId,
    Guid VariantId,
    string ProductName,
    string VariantLabel,
    string? Sku,
    decimal Quantity,
    decimal UnitCost,
    decimal LineTotal,
    decimal AllocatedFreight,
    decimal AllocatedDiscount,
    decimal LandedUnitCost)
{
    public static PurchaseItemResponse From(PurchaseItem item) =>
        new(item.Id, item.ProductId, item.VariantId, item.ProductName, item.VariantLabel, item.Sku,
            item.Quantity, item.UnitCost, item.LineTotal, item.AllocatedFreight, item.AllocatedDiscount,
            item.LandedUnitCost);
}

/// <param name="Status">draft, received or cancelled (<see cref="PurchaseStatusNames"/>).</param>
public sealed record PurchaseResponse(
    Guid Id,
    int Number,
    Guid? SupplierId,
    string? SupplierName,
    DateOnly PurchaseDate,
    string? InvoiceNumber,
    decimal Subtotal,
    decimal Freight,
    decimal Discount,
    decimal Total,
    string? Notes,
    string Status,
    DateTimeOffset? ReceivedAt,
    DateTimeOffset? CancelledAt,
    int Version,
    IReadOnlyList<PurchaseItemResponse> Items,
    DateTimeOffset CreatedAt,
    string CreatedBy)
{
    public static PurchaseResponse From(Purchase purchase, string? supplierName) =>
        new(purchase.Id, purchase.Number, purchase.SupplierId, supplierName, purchase.PurchaseDate,
            purchase.InvoiceNumber, purchase.Subtotal, purchase.Freight, purchase.Discount, purchase.Total,
            purchase.Notes, PurchaseStatusNames.ToName(purchase.Status), purchase.ReceivedAt, purchase.CancelledAt,
            purchase.Version,
            purchase.Items.OrderBy(i => i.SortOrder).Select(PurchaseItemResponse.From).ToList(),
            purchase.CreatedAt, purchase.CreatedBy);
}
