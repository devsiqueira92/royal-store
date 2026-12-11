using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.StoreSurveys.Queries.GetStoreSurvey;

public sealed class GetStoreSurveyQueryHandler(IStoreSurveyRepository repository)
    : IRequestHandler<GetStoreSurveyQuery, Result<StoreSurveyResponse?>>
{
    public async Task<Result<StoreSurveyResponse?>> Handle(GetStoreSurveyQuery query, CancellationToken cancellationToken)
    {
        var survey = await repository.GetCurrentAsync(cancellationToken);
        return Result<StoreSurveyResponse?>.Success(survey is null ? null : StoreSurveyResponse.From(survey));
    }
}
