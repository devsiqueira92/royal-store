using RoyalStore.Infrastructure.Notifications;

namespace RoyalStore.Infrastructure.Tests.Notifications;

/// <summary>Which day the job works on. São Paulo is UTC-3.</summary>
public sealed class CustomerBirthdayWorkerTests
{
    private static readonly TimeZoneInfo SaoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    [Theory]
    [InlineData("2026-12-03T09:00:00Z", "2026-12-03")] // 06:00
    [InlineData("2026-12-04T02:30:00Z", "2026-12-03")] // 23:30: in UTC it is already the 4th
    [InlineData("2026-12-03T08:59:00Z", null)] // 05:59
    [InlineData("2026-12-04T03:30:00Z", null)] // 00:30 of the 4th
    public void Follows_the_stores_calendar_from_the_run_hour_on(string utcNow, string? expected) =>
        Assert.Equal(
            expected is null ? null : DateOnly.Parse(expected),
            CustomerBirthdayWorker.DayToRun(DateTimeOffset.Parse(utcNow), SaoPaulo, runHour: 6));
}
