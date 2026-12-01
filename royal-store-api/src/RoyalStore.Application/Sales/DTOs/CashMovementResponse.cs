using RoyalStore.Domain.Payments;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Application.Sales.DTOs;

public record CashMovementResponse(
    Guid Id,
    Guid CashShiftId,
    string Type,
    decimal Amount,
    string? Description,
    /// <summary>Payment methods of a sale movement (enum values); empty for the other types.</summary>
    IReadOnlyList<PaymentMethodType> PaymentMethods,
    string? UserId,
    DateTime MovedAt)
{
    public static CashMovementResponse From(CashMovement movement) =>
        new(movement.Id,
            movement.CashShiftId,
            movement.Type switch
            {
                MovementType.In => "supplement",
                MovementType.Out => "withdrawal",
                MovementType.Sale => "sale",
                _ => movement.Type.ToString().ToLowerInvariant(),
            },
            movement.Amount,
            movement.Description,
            movement.PaymentMethods,
            movement.UserId,
            movement.MovedAt);
}
