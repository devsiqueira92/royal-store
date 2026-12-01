using FluentValidation;

namespace RoyalStore.Application.Dashboard.Queries.GetSalesDashboard;

public sealed class GetSalesDashboardValidator : AbstractValidator<GetSalesDashboardQuery>
{
    public GetSalesDashboardValidator()
    {
        RuleFor(q => q.TimeZone)
            .Must(zone => zone is null || TimeZoneInfo.TryFindSystemTimeZoneById(zone, out _))
            .WithErrorCode("dashboard.time_zone_invalid")
            .WithMessage("Time zone must be a valid IANA time zone id.");

        RuleFor(q => q)
            .Must(q => q.Month is null || q.CompareMonth is null || !SameMonth(q.Month.Value, q.CompareMonth.Value))
            .WithErrorCode("dashboard.compare_month_same")
            .WithMessage("The comparison month must differ from the month shown.");
    }

    private static bool SameMonth(DateOnly a, DateOnly b) => a.Year == b.Year && a.Month == b.Month;
}
