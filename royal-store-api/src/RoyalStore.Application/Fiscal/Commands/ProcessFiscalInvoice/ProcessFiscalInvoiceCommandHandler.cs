using MediatR;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Fiscal;
using AddonCodes = RoyalStore.Domain.Billing.AddonCodes;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Application.Fiscal.Commands.ProcessFiscalInvoice;

/// <summary>Issues the NFC-e of a sale. Runs inside the sale's tenant scope (see the fiscal worker).</summary>
public sealed class ProcessFiscalInvoiceCommandHandler(
    ISaleRepository saleRepository,
    IFiscalIssuerRepository issuerRepository,
    IFiscalApiService fiscalApiService,
    ITenantAddonAccess addonAccess,
    IUnitOfWork unitOfWork) : IRequestHandler<ProcessFiscalInvoiceCommand, Result>
{
    public async Task<Result> Handle(ProcessFiscalInvoiceCommand request, CancellationToken cancellationToken)
    {
        var sale = await saleRepository.GetForInvoicingAsync(request.SaleId, cancellationToken);
        if (sale is null)
            return Result.Failure(Error.NotFound("sale.not_found", $"Sale {request.SaleId} not found."));

        if (sale.FiscalStatus != InvoiceStatus.Pending)
            return Result.Success();

        // Not a rejection either way: the sale is issued once the store has the module and finishes its setup.
        FiscalResult fiscalResult;
        if (!await addonAccess.HasAsync(AddonCodes.FiscalIssuing, cancellationToken))
        {
            fiscalResult = FiscalResult.Failure(FiscalErrors.ModuleInactive.Message, isDefinitive: false);
        }
        else
        {
            var issuer = await issuerRepository.GetCurrentAsync(cancellationToken);
            fiscalResult = issuer is { CanIssue: true }
                ? await fiscalApiService.EmitInvoiceAsync(sale, issuer, cancellationToken)
                : FiscalResult.Failure("The store is not set up to issue NFC-e (fiscal issuer or provider token missing).",
                    isDefinitive: false);
        }

        if (fiscalResult.IsSuccess)
            sale.UpdateFiscalStatus(InvoiceStatus.Authorized, fiscalResult.ExternalId, fiscalResult.ReceiptPrintUrl, null);
        else if (fiscalResult.IsDefinitiveFailure)
            sale.UpdateFiscalStatus(InvoiceStatus.Rejected, null, null, fiscalResult.ErrorMessage);
        else
            sale.UpdateFiscalStatus(InvoiceStatus.Pending, null, null, fiscalResult.ErrorMessage);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
