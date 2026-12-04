using System.ComponentModel.DataAnnotations;

namespace RoyalStore.Application.Options;

/// <summary>Scheduling of the customer birthday notifications (070).</summary>
public sealed class CustomerBirthdayOptions
{
    public const string SectionName = "CustomerBirthdays";

    /// <summary>Set false to stop creating them. The ones already created stay in the inboxes.</summary>
    public bool Enabled { get; init; } = true;

    /// <summary>
    /// IANA zone that says what day it is. One for every store: they have no time zone of their own, and from
    /// the default <see cref="RunHour"/> on, the whole of Brazil is on the same day.
    /// </summary>
    [Required]
    public string TimeZone { get; init; } = "America/Sao_Paulo";

    /// <summary>Hour of the day, in <see cref="TimeZone"/>, from which the day's notifications are created.</summary>
    [Range(0, 23)]
    public int RunHour { get; init; } = 6;

    /// <summary>
    /// How often it runs again during the day. A run only creates what is missing: a customer registered since the
    /// last one, or a store whose run failed.
    /// </summary>
    [Range(1, 1440)]
    public int PollIntervalMinutes { get; init; } = 60;

    /// <summary>Past days each run also covers, for days the API did not run at all (a host that sleeps on a Sunday
    /// without visits).</summary>
    [Range(0, 30)]
    public int CatchUpDays { get; init; } = 3;
}
