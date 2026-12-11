using MediatR;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.StoreSurveys.Queries.GetStoreSurvey;

/// <summary>The store's onboarding survey. Null while it was not answered.</summary>
public sealed record GetStoreSurveyQuery : IRequest<Result<StoreSurveyResponse?>>;
