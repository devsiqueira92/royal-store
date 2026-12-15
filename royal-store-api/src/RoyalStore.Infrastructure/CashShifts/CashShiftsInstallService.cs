using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RoyalStore.Application.Abstractions;
using RoyalStore.Application.Options;

namespace RoyalStore.Infrastructure.CashShifts;

/// <summary>Cash shifts closed at the end of their day. Discovered through IInstallService (Constitution VI).</summary>
public sealed class CashShiftsInstallService : IInstallService
{
    public void Install(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<CashShiftAutoCloseOptions>()
            .BindConfiguration(CashShiftAutoCloseOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(options => TimeZoneInfo.TryFindSystemTimeZoneById(options.TimeZone, out _),
                $"{CashShiftAutoCloseOptions.SectionName}:{nameof(CashShiftAutoCloseOptions.TimeZone)} is not a known time zone.")
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddHostedService<CashShiftAutoCloseWorker>();
    }
}
