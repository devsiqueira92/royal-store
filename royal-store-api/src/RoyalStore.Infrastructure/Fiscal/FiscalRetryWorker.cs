using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Fiscal;
using RoyalStore.Application.Abstractions.Services;

namespace RoyalStore.Infrastructure.Fiscal;

/// <summary>
/// Puts back in the fiscal queue every sale whose NFC-e is still pending: the queue lives in memory, so what it held
/// is lost on a restart, and a sale that failed for a passing reason (provider down, store not set up yet) is never
/// tried again by it. Runs on start and then every <see cref="FiscalRetryOptions.IntervalMinutes"/>.
/// </summary>
/// <remarks>Each store is read inside its own <see cref="ITenantScope"/>, with the DI scope created inside it, as the
/// other workers do: the tenant query filter stays the only isolation. A sale queued twice is harmless: the queue has
/// one consumer, and the handler skips a sale that is no longer pending.</remarks>
public sealed class FiscalRetryWorker(
    IServiceScopeFactory scopeFactory,
    ITenantScope tenantScope,
    IFiscalReceiptQueue queue,
    TimeProvider timeProvider,
    IOptions<FiscalRetryOptions> options,
    ILogger<FiscalRetryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            logger.LogInformation("Fiscal retry worker is disabled by configuration.");
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(settings.IntervalMinutes), timeProvider);
        do
        {
            try
            {
                await RunAsync(settings, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Fiscal retry round failed. The worker will try again on the next round.");
            }
        }
        while (await WaitAsync(timer, stoppingToken));
    }

    private async Task RunAsync(FiscalRetryOptions settings, CancellationToken ct)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var soldAfter = now.AddDays(-settings.MaxAgeDays);
        var soldBefore = now.AddMinutes(-settings.MinAgeMinutes);
        var queued = 0;

        foreach (var tenantId in await GetTenantIdsAsync(ct))
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                using var tenant = tenantScope.Begin(tenantId);
                await using var scope = scopeFactory.CreateAsyncScope();

                // A store not set up to issue would only be told so again.
                var issuer = await scope.ServiceProvider.GetRequiredService<IFiscalIssuerRepository>().GetCurrentAsync(ct);
                if (issuer is not { CanIssue: true })
                    continue;

                var saleIds = await scope.ServiceProvider.GetRequiredService<ISaleRepository>()
                    .GetPendingInvoiceIdsAsync(soldAfter, soldBefore, settings.BatchSize, ct);
                foreach (var saleId in saleIds)
                    await queue.QueueSaleAsync(tenantId, saleId, ct);
                queued += saleIds.Count;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Fiscal retry failed for tenant {TenantId}. Continuing with the others.", tenantId);
            }
        }

        if (queued > 0)
            logger.LogInformation("Fiscal retry queued {Count} pending NFC-e again.", queued);
    }

    private async Task<IReadOnlyList<Guid>> GetTenantIdsAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ITenantRepository>().GetAllIdsAsync(ct);
    }

    private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken ct)
    {
        try
        {
            return await timer.WaitForNextTickAsync(ct);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
