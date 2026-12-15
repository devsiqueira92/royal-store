using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Fiscal;
using RoyalStore.Application.Fiscal;
using RoyalStore.Application.Fiscal.Commands.ProcessFiscalInvoice;
using RoyalStore.Application.Fiscal.Commands.ReissueFiscalInvoice;
using RoyalStore.Domain.Sales;
using static RoyalStore.Infrastructure.Tests.Fakes;

namespace RoyalStore.Infrastructure.Tests.Fiscal;

/// <summary>Without the fiscal add-on (FISCAL-NFE) the store issues nothing: the provider is never called.</summary>
public sealed class FiscalModuleGatingTests
{
    private static readonly Guid Tenant = Guid.NewGuid();

    private static readonly ITenantAddonAccess NoModule =
        Fake<ITenantAddonAccess>(("HasAsync", _ => Task.FromResult(false)));

    private static Sale PendingSale() =>
        Sale.Create(Guid.NewGuid(), Tenant, null, null, null, 10m, 0, 0, 0, 0, 10m, 0, 0,
            FulfillmentMode.Pickup, "main", SaleAddress.Empty, null, DateTime.UtcNow, DateTime.UtcNow).Value;

    [Fact]
    public async Task Processing_keeps_the_sale_pending_without_calling_the_provider()
    {
        var sale = PendingSale();
        var providerCalls = 0;
        var handler = new ProcessFiscalInvoiceCommandHandler(
            Fake<ISaleRepository>(("GetForInvoicingAsync", _ => Task.FromResult<Sale?>(sale))),
            Fake<IFiscalIssuerRepository>(),
            Fake<IFiscalApiService>(("EmitInvoiceAsync", _ => { providerCalls++; return null; })),
            NoModule,
            Fake<IUnitOfWork>());

        var result = await handler.Handle(new ProcessFiscalInvoiceCommand(sale.Id), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(0, providerCalls);
        Assert.Equal((InvoiceStatus.Pending, FiscalErrors.ModuleInactive.Message),
            (sale.FiscalStatus, sale.FiscalErrorMessage));
    }

    [Fact]
    public async Task Reissuing_is_refused()
    {
        var loaded = false;
        var handler = new ReissueFiscalInvoiceCommandHandler(
            Fake<ISaleRepository>(("GetForInvoicingAsync", _ => { loaded = true; return Task.FromResult<Sale?>(null); })),
            Fake<IProductRepository>(),
            Fake<IIbsCbsRepository>(),
            Fake<IFiscalReceiptQueue>(),
            NoModule,
            Fake<IUnitOfWork>());

        var result = await handler.Handle(new ReissueFiscalInvoiceCommand(Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(FiscalErrors.ModuleInactive, result.Error);
        Assert.False(loaded);
    }
}
