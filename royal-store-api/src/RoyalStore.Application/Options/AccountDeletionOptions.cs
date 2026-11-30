using System.ComponentModel.DataAnnotations;

namespace RoyalStore.Application.Options;

/// <summary>Grace period and purge schedule of account deletion (068).</summary>
public sealed class AccountDeletionOptions
{
    public const string SectionName = "AccountDeletion";

    [Range(0, 365)]
    public int GracePeriodDays { get; init; } = 30;

    /// <summary>Set false to stop the scheduled purge (requests keep being accepted and locked out).</summary>
    public bool PurgeEnabled { get; init; } = true;

    [Range(0, 23)]
    public int RunHourUtc { get; init; } = 3;

    [Range(1, 1440)]
    public int PollIntervalMinutes { get; init; } = 30;

    /// <summary>Upper bound of requests executed per run, so one run never holds the database for long.</summary>
    [Range(1, 1000)]
    public int BatchSize { get; init; } = 50;
}
