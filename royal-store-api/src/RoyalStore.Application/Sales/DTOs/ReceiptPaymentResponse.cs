using RoyalStore.Domain.Payments;

namespace RoyalStore.Application.Sales.DTOs;

/// <summary><paramref name="PaymentMethod"/> is the enum (a number in JSON), translated by the client
/// into the user's language when the receipt is shown or printed. Null only if the catalog entry
/// can't be resolved.</summary>
public record ReceiptPaymentResponse(PaymentMethodType? PaymentMethod, decimal Amount);
