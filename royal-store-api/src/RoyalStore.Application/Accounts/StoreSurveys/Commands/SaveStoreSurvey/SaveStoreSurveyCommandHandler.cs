using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Accounts.Common;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Tenants;

namespace RoyalStore.Application.Accounts.StoreSurveys.Commands.SaveStoreSurvey;

public sealed class SaveStoreSurveyCommandHandler(
    IStoreSurveyRepository repository,
    ITenantContext tenantContext,
    IUnitOfWork unitOfWork)
    : IRequestHandler<SaveStoreSurveyCommand, Result<StoreSurveyResponse>>
{
    public async Task<Result<StoreSurveyResponse>> Handle(SaveStoreSurveyCommand command, CancellationToken cancellationToken)
    {
        // The validator already refused anything that is not a name.
        ApiNames.TryParse<StoreSegment>(command.Segment, out var segment);
        ApiNames.TryParse<InventoryControlMethod>(command.InventoryControl, out var inventoryControl);
        ApiNames.TryParse<AcquisitionChannel>(command.AcquisitionChannel, out var channel);

        var survey = await repository.GetCurrentAsync(cancellationToken);
        if (survey is null)
        {
            var created = StoreSurvey.Create(tenantContext.TenantId, segment, inventoryControl,
                command.UsesManagementSystem, command.CurrentSystem, channel);
            if (created.IsFailure)
                return created.Error;

            survey = created.Value;
            await repository.AddAsync(survey, cancellationToken);
        }
        else
        {
            var updated = survey.Update(segment, inventoryControl, command.UsesManagementSystem,
                command.CurrentSystem, channel);
            if (updated.IsFailure)
                return updated.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return StoreSurveyResponse.From(survey);
    }
}
