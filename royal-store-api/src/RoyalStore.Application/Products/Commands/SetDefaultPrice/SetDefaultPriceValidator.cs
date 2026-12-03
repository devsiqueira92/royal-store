using FluentValidation;

namespace RoyalStore.Application.Products.Commands.SetDefaultPrice;

public sealed class SetDefaultPriceValidator : AbstractValidator<SetDefaultPriceCommand>
{
    public SetDefaultPriceValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();

        // The column is decimal(18,2): a third decimal would be rounded away without a word.
        RuleFor(x => x.SalePrice)
            .GreaterThan(0)
            .PrecisionScale(18, 2, ignoreTrailingZeros: true);
    }
}
