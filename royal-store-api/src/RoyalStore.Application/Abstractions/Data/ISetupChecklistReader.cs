using RoyalStore.Application.Dashboard.DTOs;

namespace RoyalStore.Application.Abstractions.Data;

/// <summary>Existence checks behind the home page's setup checklist, scoped to the current tenant.</summary>
public interface ISetupChecklistReader
{
    Task<SetupChecklistResponse> GetAsync(string userId, CancellationToken ct = default);
}
