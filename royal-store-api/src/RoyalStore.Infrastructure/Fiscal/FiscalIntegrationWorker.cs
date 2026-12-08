using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RoyalStore.Application.Abstractions.Fiscal;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Fiscal.Commands.ProcessFiscalInvoice;

namespace RoyalStore.Infrastructure.Fiscal;

/// <summary>Issues the NFC-e of each queued sale. Every job runs inside its sale's <see cref="ITenantScope"/>, with
/// the DI scope (and DbContext) created inside it: otherwise the tenant query filter would hide the sale.</summary>
public sealed class FiscalIntegrationWorker(
    IFiscalReceiptQueue queue,
    IServiceScopeFactory scopeFactory,
    ITenantScope tenantScope,
    ILogger<FiscalIntegrationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in queue.DequeueAsync(stoppingToken))
        {
            try
            {
                using var tenant = tenantScope.Begin(job.TenantId);
                await using var scope = scopeFactory.CreateAsyncScope();
                var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                var result = await mediator.Send(new ProcessFiscalInvoiceCommand(job.SaleId), stoppingToken);
                if (result.IsFailure)
                    logger.LogWarning("Fiscal invoice for sale {SaleId} not processed: {Error}.", job.SaleId, result.Error.Message);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Error processing fiscal invoice for sale {SaleId}. Continuing.", job.SaleId);
            }
        }
    }
}
