using RoyalStore.Domain.Tenants;

namespace RoyalStore.Application.Abstractions.Data;

public interface IStoreSurveyRepository
{
    /// <summary>The current store's answers (one per tenant), or null when not answered yet.</summary>
    Task<StoreSurvey?> GetCurrentAsync(CancellationToken ct = default);
    Task AddAsync(StoreSurvey survey, CancellationToken ct = default);
}
