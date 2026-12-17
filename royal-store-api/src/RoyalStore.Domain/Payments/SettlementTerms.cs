namespace RoyalStore.Domain.Payments;

/// <summary>
/// When the money of a payment reaches the store: the first installment <see cref="FirstDays"/> after the
/// sale (D+N), each next one <see cref="IntervalDays"/> later. An interval of 0 pays every installment on
/// the same day, as when the receivables are anticipated: 1x0 is "everything in D+1", 30x30 is the card's
/// usual D+30, D+60, D+90.
/// </summary>
public readonly record struct SettlementTerms(int FirstDays, int IntervalDays)
{
    public const int MaxDays = 365;

    /// <summary>Everything on the day of the sale.</summary>
    public static readonly SettlementTerms Immediate = new(0, 0);

    /// <summary>A month counts as 30 days, as in the fees charged per month.</summary>
    private const int DaysPerMonth = 30;

    /// <summary>What a new method of this type starts with; the store may change it.</summary>
    public static SettlementTerms DefaultFor(PaymentMethodType type) => type switch
    {
        PaymentMethodType.CreditCard or PaymentMethodType.StoreCard or PaymentMethodType.BankSlip => new(30, 30),
        PaymentMethodType.DebitCard => new(1, 0),
        _ => Immediate,
    };

    /// <summary>Whether some installment is received after the day of the sale.</summary>
    public bool IsDeferred => FirstDays > 0 || IntervalDays > 0;

    /// <summary>Days after the sale each installment is received: the first item is the 1st installment.</summary>
    public IReadOnlyList<int> DaysFor(int installments)
    {
        var (first, interval) = (FirstDays, IntervalDays);
        return [.. Enumerable.Range(0, Math.Max(installments, 1)).Select(k => first + k * interval)];
    }

    /// <summary>
    /// Months the money is brought forward on average, which an anticipation fee is charged for. Without
    /// anticipation the k-th installment would fall due k months after the sale; it is received
    /// <see cref="DaysFor"/> instead. Immediate terms anticipate (n + 1) / 2 months; 30x30, none.
    /// </summary>
    public decimal AnticipatedMonthsFor(int installments)
    {
        var days = DaysFor(installments);
        var anticipated = days.Select((day, k) => Math.Max(0, (k + 1) * DaysPerMonth - day)).Sum();
        return anticipated / (decimal)(days.Count * DaysPerMonth);
    }

    internal bool IsValid => FirstDays is >= 0 and <= MaxDays && IntervalDays is >= 0 and <= MaxDays;
}
