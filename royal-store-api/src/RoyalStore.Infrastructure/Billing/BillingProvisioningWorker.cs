using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Billing.Subscriptions.Commands;
using RoyalStore.Application.Options;

namespace RoyalStore.Infrastructure.Billing;

/// <summary>
/// Each round, per store: enrolls stores that have no subscription yet and grants founders their discount
/// (<see cref="EnsureTenantBillingCommand"/>), then creates, at the provider, the customer and trial subscription of stores enrolled at registration. Each store is
/// handled inside its own <see cref="ITenantScope"/>, with the DI scope created inside it (as the other workers),
/// so the tenant query filter stays the only isolation. A failure is recorded on the subscription and retried on
/// the next round, up to <see cref="BillingOptions.MaxProvisioningAttempts"/>.
/// </summary>
public sealed class BillingProvisioningWorker(
    IServiceScopeFactory scopeFactory,
    ITenantScope tenantScope,
    TimeProvider timeProvider,
    IOptions<BillingOptions> options,
    ILogger<BillingProvisioningWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(
            TimeSpan.FromMinutes(Math.Max(1, options.Value.ProvisioningIntervalMinutes)), timeProvider);
        do
        {
            try
            {
                await RunAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Billing provisioning round failed. The worker will try again on the next round.");
            }
        }
        while (await WaitAsync(timer, stoppingToken));
    }

    private async Task RunAsync(CancellationToken ct)
    {
        IReadOnlyList<Guid> tenantIds;
        await using (var scope = scopeFactory.CreateAsyncScope())
            tenantIds = await scope.ServiceProvider.GetRequiredService<ITenantRepository>().GetAllIdsAsync(ct);

        foreach (var tenantId in tenantIds)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                using var tenant = tenantScope.Begin(tenantId);
                await using (var ensureScope = scopeFactory.CreateAsyncScope())
                {
                    // Stores that predate billing (or registered before the catalog existed): enroll them, and
                    // grant founders their discount. A failure must not keep an enrolled store from provisioning.
                    var ensured = await ensureScope.ServiceProvider.GetRequiredService<IMediator>()
                        .Send(new EnsureTenantBillingCommand(), ct);
                    if (ensured.IsFailure)
                        logger.LogWarning("Billing enrollment check failed for tenant {TenantId}: {Error}.",
                            tenantId, ensured.Error.Code);
                }

                await using var scope = scopeFactory.CreateAsyncScope();
                var result = await scope.ServiceProvider.GetRequiredService<IMediator>()
                    .Send(new ProvisionTenantSubscriptionCommand(), ct);

                if (result.IsFailure)
                    logger.LogWarning("Billing provisioning failed for tenant {TenantId}: {Error}.",
                        tenantId, result.Error.Code);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Billing provisioning failed for tenant {TenantId}. Continuing with the others.", tenantId);
            }
        }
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
