using MediatR;
using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Fiscal;
using RoyalStore.Application.Sales.Commands.RegisterSale;
using AddonCodes = RoyalStore.Domain.Billing.AddonCodes;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Fiscal;

namespace RoyalStore.Application.Fiscal.Commands.ReissueFiscalInvoice;

/// <summary>Issues a rejected NFC-e again, after the store fixed the products' fiscal data.</summary>
public sealed record ReissueFiscalInvoiceCommand(Guid SaleId) : IRequest<Result>;

/// <summary>
/// Refreshes each line's fiscal snapshot (NCM, CFOP, CST/CSOSN, IBS/CBS) and unit of measure from the catalog as it
/// is now and puts the sale back in the fiscal queue. Prices, quantities and totals are never touched. A line whose
/// product is no longer active keeps what it was sold with.
/// </summary>
public sealed class ReissueFiscalInvoiceCommandHandler(
    ISaleRepository saleRepository,
    IProductRepository productRepository,
    IIbsCbsRepository ibsCbsRepository,
    IFiscalReceiptQueue fiscalQueue,
    ITenantAddonAccess addonAccess,
    IUnitOfWork unitOfWork) : IRequestHandler<ReissueFiscalInvoiceCommand, Result>
{
    public async Task<Result> Handle(ReissueFiscalInvoiceCommand request, CancellationToken cancellationToken)
    {
        if (!await addonAccess.HasAsync(AddonCodes.FiscalIssuing, cancellationToken))
            return Result.Failure(FiscalErrors.ModuleInactive);

        var sale = await saleRepository.GetForInvoicingAsync(request.SaleId, cancellationToken);
        if (sale is null)
            return Result.Failure(Error.NotFound("sale.not_found", $"Sale {request.SaleId} not found."));

        var reopened = sale.ReopenInvoice();
        if (reopened.IsFailure)
            return reopened;

        var products = await productRepository.GetForCheckoutAsync(
            sale.Items.Select(i => i.VariantId).Distinct().ToList(), cancellationToken);
        var productById = products.ToDictionary(p => p.Id);

        var rules = await ibsCbsRepository.GetRulesAsync(FiscalOperation.Sale, cancellationToken);
        var classifications = await ibsCbsRepository.GetClassificationsByCodeAsync(
            rules.Select(r => r.ClassificationCode).Distinct().ToList(), FiscalDay.Of(sale.SoldAt), cancellationToken);

        foreach (var item in sale.Items)
        {
            if (!productById.TryGetValue(item.ProductId, out var product))
                continue;

            var rule = IbsCbsRule.MostSpecific(rules, FiscalOperation.Sale, product.TaxProfileTemplateId, product.Ncm);
            var ibsCbs = rule is null ? null : classifications.GetValueOrDefault(rule.ClassificationCode);

            var fiscal = SaleItemEnricher.BuildFiscal(product, ibsCbs);
            if (fiscal.IsFailure)
                return Result.Failure(fiscal.Error);

            var refreshed = item.RefreshFiscal(fiscal.Value, product.Type, product.UnitOfMeasure);
            if (refreshed.IsFailure)
                return Result.Failure(Error.Validation(refreshed.Error.Code, $"{item.ProductName}: {refreshed.Error.Message}"));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await fiscalQueue.QueueSaleAsync(sale.TenantId, sale.Id, cancellationToken);
        return Result.Success();
    }
}
