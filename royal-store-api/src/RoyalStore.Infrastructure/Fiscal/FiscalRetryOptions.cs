using System.ComponentModel.DataAnnotations;

namespace RoyalStore.Infrastructure.Fiscal;

/// <summary>Section <c>Fiscal:Retry</c>: how the pending NFC-e of every store are tried again.</summary>
public sealed class FiscalRetryOptions
{
    public const string Section = "Fiscal:Retry";

    public bool Enabled { get; init; } = true;

    [Range(1, 1440)]
    public int IntervalMinutes { get; init; } = 5;

    /// <summary>Younger sales are left to the queue that registered them, which is still on them.</summary>
    [Range(0, 1440)]
    public int MinAgeMinutes { get; init; } = 2;

    /// <summary>Older sales are no longer tried: the SEFAZ refuses an NFC-e issued that late, so it needs a person.</summary>
    [Range(1, 30)]
    public int MaxAgeDays { get; init; } = 7;

    /// <summary>Most sales of one store queued per round, so one store cannot hold the queue.</summary>
    [Range(1, 1000)]
    public int BatchSize { get; init; } = 100;
}
