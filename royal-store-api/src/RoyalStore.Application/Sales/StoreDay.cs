namespace RoyalStore.Application.Sales;

/// <summary>The store's calendar day of an instant, and the instants that bound a day, in a given time zone.</summary>
public static class StoreDay
{
    public static readonly TimeOnly LastSecond = new(23, 59, 59);

    public static DateOnly Of(DateTime utc, TimeZoneInfo zone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone));

    /// <summary>Midnight that opens <paramref name="day"/>, in UTC.</summary>
    public static DateTime StartUtc(DateOnly day, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(TimeOnly.MinValue), zone);

    /// <summary>23:59:59 of <paramref name="day"/>, in UTC.</summary>
    public static DateTime EndUtc(DateOnly day, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(LastSecond), zone);
}
