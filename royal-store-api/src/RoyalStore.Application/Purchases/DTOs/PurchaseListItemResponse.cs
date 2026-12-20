using RoyalStore.Application.Abstractions.Data;

namespace RoyalStore.Application.Purchases.DTOs;

public sealed record PurchaseListItemResponse(
    Guid Id,
    int Number,
    DateOnly PurchaseDate,
    Guid? SupplierId,
    string? SupplierName,
    string? InvoiceNumber,
    string Status,
    int ItemCount,
    decimal Total,
    DateTimeOffset? ReceivedAt)
{
    public static PurchaseListItemResponse From(PurchaseListRow row) =>
        new(row.Id, row.Number, row.PurchaseDate, row.SupplierId, row.SupplierName, row.InvoiceNumber,
            PurchaseStatusNames.ToName(row.Status), row.ItemCount, row.Total, row.ReceivedAt);
}
