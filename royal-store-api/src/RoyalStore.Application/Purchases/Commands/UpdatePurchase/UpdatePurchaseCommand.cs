using FluentValidation;
using MediatR;
using RoyalStore.Application.Purchases.Commands.CreatePurchase;
using RoyalStore.Application.Purchases.Common;
using RoyalStore.Application.Purchases.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Purchases;

namespace RoyalStore.Application.Purchases.Commands.UpdatePurchase;

/// <summary>Replaces a draft's header and items (074 FR-005). <see cref="Items"/> is the complete list.</summary>
public sealed record UpdatePurchaseCommand(
    Guid Id,
    int Version,
    Guid? SupplierId,
    DateOnly PurchaseDate,
    string? InvoiceNumber,
    decimal Freight,
    decimal Discount,
    string? Notes,
    IReadOnlyList<PurchaseItemInput> Items) : IRequest<Result<PurchaseResponse>>;

public sealed class UpdatePurchaseValidator : AbstractValidator<UpdatePurchaseCommand>
{
    public UpdatePurchaseValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.PurchaseDate).NotEmpty();
        RuleFor(x => x.InvoiceNumber).MaximumLength(Purchase.InvoiceNumberMaxLength);
        RuleFor(x => x.Notes).MaximumLength(Purchase.NotesMaxLength);
        RuleFor(x => x.Freight).GreaterThanOrEqualTo(0).PrecisionScale(18, Purchase.MoneyDecimals, true);
        RuleFor(x => x.Discount).GreaterThanOrEqualTo(0).PrecisionScale(18, Purchase.MoneyDecimals, true);
        RuleFor(x => x.Items).NotNull().Must(i => i.Count <= Purchase.MaxItems)
            .WithMessage($"A purchase holds at most {Purchase.MaxItems} items.");
        RuleForEach(x => x.Items).SetValidator(new PurchaseItemInputValidator());
    }
}
