using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Accounts.Deletion.Commands.PurgeAccount;
using RoyalStore.Application.Options;

namespace RoyalStore.Infrastructure.Accounts;

/// <summary>
/// Executes account deletions whose 30-day grace period ended (068), once a day.
/// </summary>
/// <remarks>
/// Each request runs in its own DI scope (and DbContext), created inside an <see cref="ITenantScope"/>
/// of the request's tenant — same pattern as ExpenseRecurrenceWorker — so the audit interceptor and
/// any filtered query in the pipeline see the right store. One failing request never stops the
/// others; it stays pending and is retried on the next run.
/// </remarks>
public sealed class AccountPurgeWorker(
    IServiceScopeFactory scopeFactory,
    ITenantScope tenantScope,
    IOptions<AccountDeletionOptions> options,
    ILogger<AccountPurgeWorker> logger) : BackgroundService
{
    private DateOnly? _lastRunDate;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;

        if (!settings.PurgeEnabled)
        {
            logger.LogInformation("Account purge worker is disabled by configuration; no scheduled deletion will run.");
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(settings.PollIntervalMinutes));

        logger.LogInformation(
            "Account purge worker started. Daily run at {RunHourUtc}:00 UTC, polling every {PollIntervalMinutes} minutes.",
            settings.RunHourUtc, settings.PollIntervalMinutes);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var now = DateTimeOffset.UtcNow;
                var today = DateOnly.FromDateTime(now.UtcDateTime);

                if (now.Hour >= settings.RunHourUtc && _lastRunDate != today)
                {
                    await RunAsync(now, settings.BatchSize, stoppingToken);
                    _lastRunDate = today;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Account purge run failed. The worker will try again on the next cycle.");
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

    private async Task RunAsync(DateTimeOffset now, int batchSize, CancellationToken ct)
    {
        var due = await GetDueAsync(now, batchSize, ct);
        var completed = 0;
        var failed = 0;

        foreach (var request in due)
        {
            if (ct.IsCancellationRequested)
                break;

            try
            {
                // Ambient tenant first, then the DI scope, so the DbContext resolved inside filters on it.
                using var scope = tenantScope.Begin(request.TenantId);
                await using var serviceScope = scopeFactory.CreateAsyncScope();

                var mediator = serviceScope.ServiceProvider.GetRequiredService<IMediator>();
                var result = await mediator.Send(new PurgeAccountCommand(request.Id), ct);

                if (result.IsSuccess)
                    completed++;
                else
                    failed++;
            }
            catch (Exception ex)
            {
                failed++;
                logger.LogError(ex, "Account deletion {DeletionRequestId} threw for tenant {TenantId}. Continuing.",
                    request.Id, request.TenantId);
            }
        }

        // Logged on every run, including empty ones (Constitution VII).
        logger.LogInformation(
            "Account purge run complete at {RunAt}: {DueCount} due, {Completed} completed, {Failed} failed.",
            now, due.Count, completed, failed);
    }

    private async Task<IReadOnlyList<Domain.Accounts.AccountDeletionRequest>> GetDueAsync(
        DateTimeOffset now, int batchSize, CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IAccountDeletionRequestRepository>();
        return await repository.GetDueAsync(now, batchSize, ct);
    }
}
