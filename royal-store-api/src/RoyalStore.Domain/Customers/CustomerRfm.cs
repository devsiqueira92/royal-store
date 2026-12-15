namespace RoyalStore.Domain.Customers;

/// <summary>Where a customer stands by recency, frequency and monetary value. A reading of past sales, never stored.</summary>
public enum RfmSegment
{
    NoPurchases,
    Champion,
    Loyal,
    New,
    AtRisk,
    Lost,
    Regular,
}

/// <summary>
/// RFM scores (1 to 5, 0 without purchases) of one customer. Frequency and monetary value count the last
/// <see cref="WindowDays"/> days; monetary value is relative to what the store's buying customers spent on
/// average in the same window, so a score means the same in a bakery and in a furniture store.
/// </summary>
public sealed record CustomerRfm(int RecencyScore, int FrequencyScore, int MonetaryScore, RfmSegment Segment)
{
    public const int WindowDays = 365;

    /// <summary>Past this many days without buying, recency scores 2 or less: the customer may be slipping away.</summary>
    public const int LapsedAfterDays = 90;

    public static readonly CustomerRfm NoPurchases = new(0, 0, 0, RfmSegment.NoPurchases);

    /// <summary>Whole calendar days from <paramref name="lastPurchaseAt"/> to <paramref name="now"/>, never negative.</summary>
    public static int DaysSince(DateTime lastPurchaseAt, DateTime now) =>
        Math.Max(0, (now.Date - lastPurchaseAt.Date).Days);

    /// <param name="daysSinceLastPurchase">Null when the customer never bought.</param>
    /// <param name="purchasesInWindow">Purchases in the last <see cref="WindowDays"/> days.</param>
    /// <param name="spentInWindow">What the customer spent in the window.</param>
    /// <param name="storeAverageSpentInWindow">What the store's buying customers spent in the window, on average.</param>
    public static CustomerRfm Calculate(
        int? daysSinceLastPurchase,
        int purchasesInWindow,
        decimal spentInWindow,
        decimal storeAverageSpentInWindow)
    {
        if (daysSinceLastPurchase is not { } days)
            return NoPurchases;

        var recency = ScoreRecency(days);
        var frequency = ScoreFrequency(purchasesInWindow);
        var monetary = ScoreMonetary(spentInWindow, storeAverageSpentInWindow);

        return new CustomerRfm(recency, frequency, monetary, SegmentOf(recency, frequency, monetary, purchasesInWindow));
    }

    private static int ScoreRecency(int days) => days switch
    {
        <= 30 => 5,
        <= 60 => 4,
        <= LapsedAfterDays => 3,
        <= 180 => 2,
        _ => 1,
    };

    private static int ScoreFrequency(int purchases) => purchases switch
    {
        >= 12 => 5,
        >= 6 => 4,
        >= 3 => 3,
        2 => 2,
        _ => 1,
    };

    private static int ScoreMonetary(decimal spent, decimal storeAverage)
    {
        if (spent <= 0 || storeAverage <= 0)
            return 1;

        return (spent / storeAverage) switch
        {
            >= 2m => 5,
            >= 1.25m => 4,
            >= 0.75m => 3,
            >= 0.4m => 2,
            _ => 1,
        };
    }

    // First match wins: the order is the priority.
    private static RfmSegment SegmentOf(int recency, int frequency, int monetary, int purchasesInWindow) =>
        (recency, frequency, monetary) switch
        {
            ( >= 4, >= 4, >= 4) => RfmSegment.Champion,
            ( >= 3, >= 4, _) => RfmSegment.Loyal,
            ( >= 4, _, _) when purchasesInWindow == 1 => RfmSegment.New,
            ( <= 2, >= 3, _) or ( <= 2, _, >= 4) => RfmSegment.AtRisk,
            (1, _, _) => RfmSegment.Lost,
            _ => RfmSegment.Regular,
        };
}
