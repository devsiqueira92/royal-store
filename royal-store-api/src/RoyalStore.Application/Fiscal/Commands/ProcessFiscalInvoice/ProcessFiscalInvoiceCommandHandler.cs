using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Fiscal;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Sales;

namespace RoyalStore.Application.Fiscal.Commands.ProcessFiscalInvoice;

/// <summary>Issues the NFC-e of a sale. Runs inside the sale's tenant scope (see the fiscal worker).</summary>
public sealed class ProcessFiscalInvoiceCommandHandler(
    ISaleRepository saleRepository,
    IFiscalIssuerRepository issuerRepository,
    IFiscalApiService fiscalApiService,
    IUnitOfWork unitOfWork) : IRequestHandler<ProcessFiscalInvoiceCommand, Result>
{
    public async Task<Result> Handle(ProcessFiscalInvoiceCommand request, CancellationToken cancellationToken)
    {
        var sale = await saleRepository.GetForInvoicingAsync(request.SaleId, cancellationToken);
        if (sale is null)
            return Result.Failure(Error.NotFound("sale.not_found", $"Sale {request.SaleId} not found."));

        if (sale.FiscalStatus != InvoiceStatus.Pending)
            return Result.Success();

        var issuer = await issuerRepository.GetCurrentAsync(cancellationToken);
        var fiscalResult = issuer is { CanIssue: true }
            ? await fiscalApiService.EmitInvoiceAsync(sale, issuer, cancellationToken)
            // Not a rejection: the sale is issued once the store finishes its fiscal setup.
            : FiscalResult.Failure("The store is not set up to issue NFC-e (fiscal issuer or provider token missing).",
                isDefinitive: false);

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
