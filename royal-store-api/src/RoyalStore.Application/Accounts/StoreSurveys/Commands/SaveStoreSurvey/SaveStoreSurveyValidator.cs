using FluentValidation;
using RoyalStore.Application.Accounts.Common;
using RoyalStore.Domain.Tenants;

namespace RoyalStore.Application.Accounts.StoreSurveys.Commands.SaveStoreSurvey;

public sealed class SaveStoreSurveyValidator : AbstractValidator<SaveStoreSurveyCommand>
{
    public SaveStoreSurveyValidator()
    {
        RuleFor(x => x.Segment)
            .Must(ApiNames.IsName<StoreSegment>)
            .WithErrorCode("store_survey.invalid_segment").WithMessage("Segment is required and must be an option.");

        RuleFor(x => x.InventoryControl)
            .Must(ApiNames.IsName<InventoryControlMethod>)
            .WithErrorCode("store_survey.invalid_inventory_control")
            .WithMessage("Inventory control is required and must be an option.");

        RuleFor(x => x.AcquisitionChannel)
            .Must(ApiNames.IsName<AcquisitionChannel>)
            .WithErrorCode("store_survey.invalid_acquisition_channel")
            .WithMessage("Acquisition channel is required and must be an option.");

        RuleFor(x => x.CurrentSystem)
            .MaximumLength(StoreSurvey.CurrentSystemMaxLength)
            .WithErrorCode("store_survey.current_system_too_long");
    }
}
