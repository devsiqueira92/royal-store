using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Options;
using RoyalStore.Application.Sales.Commands.AutoCloseCashShifts;

namespace RoyalStore.Infrastructure.CashShifts;

/// <summary>Closes, in every store, the cash shifts left open past the end of their day.</summary>
/// <remarks>
/// Runs on every poll: a shift is closed at 23:59:59 of the day it was opened whatever the hour of the run, and a
/// run only touches what is still open from an earlier day. Each store runs inside an <see cref="ITenantScope"/>
/// with its own DI scope, same as CustomerBirthdayWorker.
/// </remarks>
public sealed class CashShiftAutoCloseWorker(
    IServiceScopeFactory scopeFactory,
    ITenantScope tenantScope,
    IOptions<CashShiftAutoCloseOptions> options,
    TimeProvider timeProvider,
    ILogger<CashShiftAutoCloseWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;

        if (!settings.Enabled)
        {
            logger.LogInformation("Cash shift auto-close worker is disabled by configuration; no shift will be closed.");
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(settings.PollIntervalMinutes), timeProvider);

        logger.LogInformation(
            "Cash shift auto-close worker started. Day ends in {TimeZone}; runs every {PollIntervalMinutes} minutes.",
            settings.TimeZone, settings.PollIntervalMinutes);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunForAllTenantsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Cash shift auto-close run failed. The worker will try again on the next cycle.");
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

    private async Task RunForAllTenantsAsync(CancellationToken ct)
    {
        var tenantIds = await GetTenantIdsAsync(ct);
        var closed = 0;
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
                var result = await mediator.Send(new AutoCloseCashShiftsCommand(), ct);

                if (result.IsSuccess)
                {
                    closed += result.Value;
                    continue;
                }

                failed++;
                logger.LogError("Cash shift auto-close failed for tenant {TenantId}: {ErrorCode} {ErrorMessage}.",
                    tenantId, result.Error.Code, result.Error.Message);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // One store's failure must not keep the others' shifts open; the next cycle retries it.
                failed++;
                logger.LogError(ex, "Cash shift auto-close threw for tenant {TenantId}. Continuing.", tenantId);
            }
        }

        if (closed > 0 || failed > 0)
            logger.LogInformation(
                "Cash shift auto-close run complete: {TenantsEvaluated} tenants evaluated, {ShiftsClosed} shifts closed, {TenantsFailed} tenants failed.",
                tenantIds.Count, closed, failed);
    }

    private async Task<IReadOnlyList<Guid>> GetTenantIdsAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ITenantRepository>().GetAllIdsAsync(ct);
    }
}
