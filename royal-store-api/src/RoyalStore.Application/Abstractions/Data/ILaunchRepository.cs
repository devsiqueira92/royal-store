using RoyalStore.Application.Launch;
using RoyalStore.Domain.Launch;

namespace RoyalStore.Application.Abstractions.Data;

/// <summary>Visits and signups of the public launch page. Platform data: no tenant.</summary>
public interface ILaunchRepository
{
    Task AddVisitAsync(LaunchVisit visit, CancellationToken ct = default);
    Task AddSignupAsync(LaunchSignup signup, CancellationToken ct = default);

    /// <summary>Whether someone already signed up with this email or this phone.</summary>
    Task<bool> IsSignedUpAsync(string? email, string? phone, CancellationToken ct = default);

    Task<LaunchSignup?> GetSignupAsync(Guid id, CancellationToken ct = default);
    void RemoveSignup(LaunchSignup signup);

    /// <summary>Newest first.</summary>
    Task<IReadOnlyList<LaunchSignup>> GetSignupsPageAsync(
        LaunchSignupsCursor? after, int take, CancellationToken ct = default);

    Task<LaunchStatsResponse> GetStatsAsync(CancellationToken ct = default);
}
