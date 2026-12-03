using FluentValidation;

namespace RoyalStore.Application.Products.Commands.SetDefaultPrices;

public sealed class SetDefaultPricesValidator : AbstractValidator<SetDefaultPricesCommand>
{
    public const int MaxProducts = 500;

    public SetDefaultPricesValidator()
    {
        RuleFor(x => x.Prices)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(prices => prices.Count <= MaxProducts)
            .WithMessage($"At most {MaxProducts} products can be repriced at once.")
            .Must(prices => prices.All(p => p is not null))
            .WithMessage("Every price needs a product.")
            .Must(prices => prices.DistinctBy(p => p.ProductId).Count() == prices.Count)
            .WithMessage("A product can be repriced only once per request.");

        RuleForEach(x => x.Prices).ChildRules(price =>
        {
            price.RuleFor(p => p.ProductId).NotEmpty();

            // The column is decimal(18,2): a third decimal would be rounded away without a word.
            price.RuleFor(p => p.SalePrice)
                .GreaterThan(0)
                .PrecisionScale(18, 2, ignoreTrailingZeros: true);
        });
    }
}
