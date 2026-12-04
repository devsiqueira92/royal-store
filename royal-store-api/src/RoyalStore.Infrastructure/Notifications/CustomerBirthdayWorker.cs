using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Notifications.Commands.NotifyCustomerBirthdays;
using RoyalStore.Application.Options;

namespace RoyalStore.Infrastructure.Notifications;

/// <summary>Creates the customer birthday notifications of every store (070).</summary>
/// <remarks>
/// Unlike the other daily workers, it runs again on every poll instead of once a day: a customer registered in the
/// afternoon, or a store whose morning run failed, cannot wait for tomorrow. Each run creates only what is missing,
/// which is safe because publishing is idempotent.
/// <para>
/// Each store runs inside an <see cref="ITenantScope"/> with its own DI scope, same as ExpenseRecurrenceWorker.
/// </para>
/// </remarks>
public sealed class CustomerBirthdayWorker(
    IServiceScopeFactory scopeFactory,
    ITenantScope tenantScope,
    IOptions<CustomerBirthdayOptions> options,
    TimeProvider timeProvider,
    ILogger<CustomerBirthdayWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;

        if (!settings.Enabled)
        {
            logger.LogInformation("Customer birthday worker is disabled by configuration; no notification will be created.");
            return;
        }

        var zone = TimeZoneInfo.FindSystemTimeZoneById(settings.TimeZone);
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(settings.PollIntervalMinutes), timeProvider);

        logger.LogInformation(
            "Customer birthday worker started. Runs from {RunHour}:00 in {TimeZone}, every {PollIntervalMinutes} minutes.",
            settings.RunHour, settings.TimeZone, settings.PollIntervalMinutes);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (DayToRun(timeProvider.GetUtcNow(), zone, settings.RunHour) is { } today)
                    await RunForAllTenantsAsync(today, settings.CatchUpDays, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Customer birthday run failed. The worker will try again on the next cycle.");
            }

            try
            {
                await timer.WaitForNextTickAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    /// <summary>The calendar day in <paramref name="zone"/>; null before <paramref name="runHour"/>, when the day's
    /// notifications are not due yet.</summary>
    internal static DateOnly? DayToRun(DateTimeOffset utcNow, TimeZoneInfo zone, int runHour)
    {
        var local = TimeZoneInfo.ConvertTime(utcNow, zone);
        return local.Hour >= runHour ? DateOnly.FromDateTime(local.DateTime) : null;
    }

    private async Task RunForAllTenantsAsync(DateOnly today, int catchUpDays, CancellationToken ct)
    {
        var tenantIds = await GetTenantIdsAsync(ct);
        var created = 0;
        var failed = 0;

        foreach (var tenantId in tenantIds)
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                // Ambient tenant first, then the DI scope, so the DbContext resolved inside filters on it.
                using var scope = tenantScope.Begin(tenantId);
                await using var serviceScope = scopeFactory.CreateAsyncScope();

                var mediator = serviceScope.ServiceProvider.GetRequiredService<IMediator>();
                var result = await mediator.Send(new NotifyCustomerBirthdaysCommand(today, catchUpDays), ct);

                if (result.IsSuccess)
                {
                    created += result.Value;
                    continue;
                }

                failed++;
                logger.LogError("Customer birthday run failed for tenant {TenantId}: {ErrorCode} {ErrorMessage}.",
                    tenantId, result.Error.Code, result.Error.Message);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // One store's failure must not cost the others their notifications; the next cycle retries it.
                failed++;
                logger.LogError(ex, "Customer birthday run threw for tenant {TenantId}. Continuing.", tenantId);
            }
        }

        // Logged on every run, including the ones that created nothing (Constitution VII).
        logger.LogInformation(
            "Customer birthday run complete for {RunDate}: {TenantsEvaluated} tenants evaluated, {NotificationsCreated} notifications created, {TenantsFailed} tenants failed.",
            today, tenantIds.Count, created, failed);
    }

    private async Task<IReadOnlyList<Guid>> GetTenantIdsAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ITenantRepository>().GetAllIdsAsync(ct);
    }
}
