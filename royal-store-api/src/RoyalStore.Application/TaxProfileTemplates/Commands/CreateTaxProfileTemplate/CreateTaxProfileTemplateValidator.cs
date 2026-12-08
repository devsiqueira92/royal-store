using RoyalStore.Application.Common.Validation;
using FluentValidation;
using Microsoft.Extensions.Options;
using RoyalStore.Application.Common;

namespace RoyalStore.Application.TaxProfileTemplates.Commands.CreateTaxProfileTemplate;

public sealed class CreateTaxProfileTemplateValidator : AbstractValidator<CreateTaxProfileTemplateCommand>
{
    public CreateTaxProfileTemplateValidator(IOptions<FeatureOptions> options)
    {
        var features = options.Value;

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(100);

        When(x => x.Description is not null, () =>
            RuleFor(x => x.Description).MaximumLength(500));

        RuleFor(x => x.TargetItemType).IsInEnum();

        RuleFor(x => x.DefaultCfop).NfceCfop(features);
        RuleFor(x => x.IcmsCst).IcmsCode(features);
        RuleFor(x => x.PisCofinsCst).PisCofinsCst(features);
    }
}
