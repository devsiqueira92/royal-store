namespace RoyalStore.Application.Fiscal;

/// <summary>The calendar day an invoice is issued on. Never the UTC one: after 21:00 in Brazil it is already the next
/// day, and a tax table may have changed with it.</summary>
public static class FiscalDay
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public static DateOnly Of(DateTimeOffset instant) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, Zone).DateTime);
}
