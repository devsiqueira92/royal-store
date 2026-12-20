using FluentValidation;
using RoyalStore.Application.Purchases.Common;
using RoyalStore.Domain.Purchases;

namespace RoyalStore.Application.Purchases.Commands.CreatePurchase;

public sealed class CreatePurchaseValidator : AbstractValidator<CreatePurchaseCommand>
{
    public CreatePurchaseValidator()
    {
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

public sealed class PurchaseItemInputValidator : AbstractValidator<PurchaseItemInput>
{
    public PurchaseItemInputValidator()
    {
        RuleFor(x => x.VariantId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0).PrecisionScale(18, Purchase.QuantityDecimals, true);
        RuleFor(x => x.UnitCost).GreaterThanOrEqualTo(0).PrecisionScale(18, Purchase.CostDecimals, true);
    }
}
