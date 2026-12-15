using System.ComponentModel.DataAnnotations;

namespace RoyalStore.Application.Options;

/// <summary>Closing, at the end of their day, the cash shifts left open.</summary>
public sealed class CashShiftAutoCloseOptions
{
    public const string SectionName = "CashShiftAutoClose";

    /// <summary>Set false to stop closing them. Shifts already waiting for validation stay so.</summary>
    public bool Enabled { get; init; } = true;

    /// <summary>IANA zone that says when a store's day ends. One for every store: they have no time zone of their own.</summary>
    [Required]
    public string TimeZone { get; init; } = "America/Sao_Paulo";

    /// <summary>How often it looks for shifts whose day has ended. Sales made until then still count in them.</summary>
    [Range(1, 1440)]
    public int PollIntervalMinutes { get; init; } = 5;
}
