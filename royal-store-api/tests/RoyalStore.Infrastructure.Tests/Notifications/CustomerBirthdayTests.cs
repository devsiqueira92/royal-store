using RoyalStore.Domain.Customers;

namespace RoyalStore.Infrastructure.Tests.Notifications;

/// <summary>Which day a birthday falls on.</summary>
public sealed class CustomerBirthdayTests
{
    private static DateOnly? Birthday(string birthDate, string from, string to) =>
        Customer.BirthdayBetween(DateOnly.Parse(birthDate), DateOnly.Parse(from), DateOnly.Parse(to));

    [Theory]
    [InlineData("1990-12-03", "2026-12-03", "2026-12-03", "2026-12-03")] // today
    [InlineData("1990-12-01", "2026-11-30", "2026-12-03", "2026-12-01")] // inside the range
    [InlineData("1990-11-30", "2026-11-30", "2026-12-03", "2026-11-30")] // first day of the range
    [InlineData("1990-12-31", "2026-12-30", "2027-01-02", "2026-12-31")] // before New Year
    [InlineData("1990-01-01", "2026-12-30", "2027-01-02", "2027-01-01")] // after New Year
    [InlineData("2000-02-29", "2026-02-28", "2026-02-28", "2026-02-28")] // leap day in a common year
    [InlineData("2000-02-29", "2028-02-29", "2028-02-29", "2028-02-29")] // leap day in a leap year
    public void Falls_on_the_same_day_and_month(string birthDate, string from, string to, string expected) =>
        Assert.Equal(DateOnly.Parse(expected), Birthday(birthDate, from, to));

    [Theory]
    [InlineData("1990-12-04", "2026-12-03", "2026-12-03")] // tomorrow
    [InlineData("1990-11-29", "2026-11-30", "2026-12-03")] // the day before the range
    [InlineData("2000-02-29", "2028-02-28", "2028-02-28")] // in a leap year the leap day exists
    [InlineData("2000-02-29", "2026-03-01", "2026-03-01")]
    [InlineData("2026-12-03", "2026-12-03", "2026-12-03")] // the day of birth
    [InlineData("2027-01-01", "2026-12-30", "2027-01-02")]
    public void Any_other_day_is_not_a_birthday(string birthDate, string from, string to) =>
        Assert.Null(Birthday(birthDate, from, to));
}
