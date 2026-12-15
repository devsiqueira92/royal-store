using RoyalStore.Domain.Payments;

namespace RoyalStore.Application.Customers.DTOs;

/// <summary>One sale of the customer, as the customer details list it.</summary>
public sealed record CustomerPurchaseResponse(
    Guid SaleId,
    DateTime SoldAt,
    decimal TotalAmount,
    IReadOnlyList<CustomerPurchaseItemResponse> Items,
    IReadOnlyList<CustomerPurchasePaymentResponse> Payments);

public sealed record CustomerPurchaseItemResponse(string ProductName, decimal Quantity, decimal TotalPrice);

/// <summary><paramref name="Name"/> is the catalog entry ("Boleto 15 dias"); <paramref name="PaymentMethod"/> is
/// the enum (a number in JSON) the client translates. Both null only if the catalog entry can't be resolved.</summary>
public sealed record CustomerPurchasePaymentResponse(string? Name, PaymentMethodType? PaymentMethod, decimal Amount);
