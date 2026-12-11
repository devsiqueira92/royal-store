using MediatR;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.StoreSurveys.Commands.SaveStoreSurvey;

/// <summary>Creates or replaces the store's onboarding survey. Enums as their camelCase names.</summary>
public sealed record SaveStoreSurveyCommand(
    string? Segment,
    string? InventoryControl,
    bool UsesManagementSystem,
    string? CurrentSystem,
    string? AcquisitionChannel) : IRequest<Result<StoreSurveyResponse>>;
