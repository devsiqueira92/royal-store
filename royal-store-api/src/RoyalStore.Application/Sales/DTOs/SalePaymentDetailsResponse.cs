using RoyalStore.Domain.Payments;

namespace RoyalStore.Application.Sales.DTOs;

/// <summary>One line the sale was settled with. <paramref name="Name"/> is the store's own name for the
/// method; <paramref name="Brand"/> is null when it is not a card.</summary>
public sealed record SalePaymentDetailsResponse(
    string Name,
    PaymentMethodType PaymentMethod,
    string? Brand,
    int Installments,
    decimal Amount);
