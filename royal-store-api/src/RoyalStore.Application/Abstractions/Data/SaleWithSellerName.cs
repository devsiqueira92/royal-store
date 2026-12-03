using RoyalStore.Application.Sales.DTOs;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Application.Abstractions.Data;

/// <summary><paramref name="Payments"/>: the lines the sale was settled with, named after their catalog
/// method (a split payment has more than one).</summary>
public sealed record SaleWithSellerName(
    Sale Sale,
    string? SellerName,
    IReadOnlyList<SalePaymentDetailsResponse> Payments);
