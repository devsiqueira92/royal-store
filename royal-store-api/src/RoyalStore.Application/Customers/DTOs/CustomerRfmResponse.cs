using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Customers;

namespace RoyalStore.Application.Customers.DTOs;

/// <summary>
/// The customer's buying summary and RFM reading. Totals cover every sale; the <c>Last12Months</c> values and
/// the frequency/monetary scores cover the last <see cref="CustomerRfm.WindowDays"/> days. Scores go 1 to 5
/// (0 without purchases). <paramref name="Segment"/> is camelCase: champion, loyal, new, atRisk, lost, regular,
/// noPurchases.
/// </summary>
public sealed record CustomerRfmResponse(
    DateTime? FirstPurchaseAt,
    DateTime? LastPurchaseAt,
    int? DaysSinceLastPurchase,
    int PurchaseCount,
    decimal TotalSpent,
    decimal AverageTicket,
    int PurchasesLast12Months,
    decimal SpentLast12Months,
    int RecencyScore,
    int FrequencyScore,
    int MonetaryScore,
    string Segment)
{
    public static CustomerRfmResponse From(CustomerPurchaseTotals totals, int? daysSinceLastPurchase, CustomerRfm rfm) =>
        new(
            totals.FirstPurchaseAt,
            totals.LastPurchaseAt,
            daysSinceLastPurchase,
            totals.PurchaseCount,
            totals.TotalSpent,
            totals.PurchaseCount == 0 ? 0m : decimal.Round(totals.TotalSpent / totals.PurchaseCount, 2),
            totals.PurchasesInWindow,
            totals.SpentInWindow,
            rfm.RecencyScore,
            rfm.FrequencyScore,
            rfm.MonetaryScore,
            ToCamelCase(rfm.Segment));

    private static string ToCamelCase(RfmSegment segment)
    {
        var name = segment.ToString();
        return char.ToLowerInvariant(name[0]) + name[1..];
    }
}
