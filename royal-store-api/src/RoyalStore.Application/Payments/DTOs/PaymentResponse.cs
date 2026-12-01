using RoyalStore.Domain.Payments;

namespace RoyalStore.Application.Payments.DTOs;

/// <summary><paramref name="PaymentMethod"/> is the enum (a number in JSON); clients translate it.</summary>
public record PaymentResponse(Guid Id, PaymentMethodType PaymentMethod, string PaymentType, int Discount, bool Active)
{
    public static PaymentResponse From(Payment payment) =>
        new(payment.Id, payment.PaymentMethod, payment.PaymentType, payment.Discount, payment.Active);
}
