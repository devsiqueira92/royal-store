using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RoyalStore.Application.Abstractions;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Options;
using RoyalStore.Infrastructure.Persistence.Repositories;

namespace RoyalStore.Infrastructure.Notifications;

/// <summary>Notifications (070). Discovered through IInstallService (Constitution VI).</summary>
public sealed class NotificationsInstallService : IInstallService
{
    public void Install(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<CustomerBirthdayOptions>()
            .BindConfiguration(CustomerBirthdayOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(options => TimeZoneInfo.TryFindSystemTimeZoneById(options.TimeZone, out _),
                $"{CustomerBirthdayOptions.SectionName}:{nameof(CustomerBirthdayOptions.TimeZone)} is not a known time zone.")
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddHostedService<CustomerBirthdayWorker>();
    }
}
