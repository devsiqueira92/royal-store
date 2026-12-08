using RoyalStore.Domain.Sales;

namespace RoyalStore.Application.Sales.DTOs;

public record SaleDetailsResponse(
    Guid Id,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal LoyaltyDiscountApplied,
    decimal PaymentDiscountApplied,
    /// <summary>Payment fees charged to the customer, part of the total.</summary>
    decimal PaymentSurcharge,
    decimal TaxAmount,
    decimal TotalAmount,
    decimal CashbackApplied,
    /// <summary>What the store should receive after <paramref name="PaymentFees"/>; null on sales made before
    /// fees were recorded.</summary>
    decimal? EstimatedNetAmount,
    IReadOnlyList<SalePaymentFeeResponse> PaymentFees,
    string FulfillmentMode,
    string? SellerName,
    string? CustomerName,
    string? CustomerLoyaltyTierName,
    /// <summary>Lines the sale was settled with; several on a split payment.</summary>
    IReadOnlyList<SalePaymentDetailsResponse> Payments,
    DateTime SoldAt,
    IReadOnlyList<SaleItemDetailsResponse> Items,
    SaleInvoiceResponse Invoice)
{
    public static SaleDetailsResponse From(Sale sale, string? sellerName,
        IReadOnlyList<SalePaymentDetailsResponse> payments) => new(
        sale.Id,
        sale.Subtotal,
        sale.DiscountAmount,
        sale.LoyaltyDiscountApplied,
        sale.PaymentDiscountApplied,
        sale.PaymentSurcharge,
        sale.TaxAmount,
        sale.TotalAmount,
        sale.CashbackApplied,
        sale.EstimatedNetAmount,
        [.. sale.Payments.SelectMany(p => p.Fees).OrderByDescending(f => f.Amount).Select(SalePaymentFeeResponse.From)],
        sale.FulfillmentMode.ToString(),
        sellerName,
        sale.CustomerSnapshot?.Name,
        sale.CustomerSnapshot?.LoyaltyTierName,
        payments,
        sale.SoldAt,
        sale.Items.Select(SaleItemDetailsResponse.From).ToList(),
        SaleInvoiceResponse.From(sale));
}

/// <summary>The sale's NFC-e: where it stands at the fiscal provider.</summary>
/// <param name="Status">Name of an <see cref="InvoiceStatus"/>: Pending, Processing, Authorized, Rejected.</param>
/// <param name="AccessKey">The 44-digit access key once authorised.</param>
/// <param name="DanfeUrl">The provider's printable DANFE once authorised.</param>
/// <param name="ErrorMessage">Why it is still pending or was rejected.</param>
public sealed record SaleInvoiceResponse(string Status, string? AccessKey, string? DanfeUrl, string? ErrorMessage)
{
    public static SaleInvoiceResponse From(Sale sale) =>
        new(sale.FiscalStatus.ToString(), sale.ExternalInvoiceId, sale.ReceiptPrintUrl, sale.FiscalErrorMessage);
}
