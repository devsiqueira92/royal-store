using RoyalStore.Domain.Payments;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Application.Abstractions.Data;

/// <summary><paramref name="PaymentMethods"/>: the distinct methods the sale was paid with, in the
/// order of its payment lines (a split payment lists more than one).</summary>
public sealed record SaleWithSellerName(
    Sale Sale,
    string? SellerName,
    IReadOnlyList<PaymentMethodType> PaymentMethods);
