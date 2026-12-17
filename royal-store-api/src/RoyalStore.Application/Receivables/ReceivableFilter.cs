namespace RoyalStore.Application.Receivables;

/// <summary>Which installments a list shows. Travels as its camelCase name.</summary>
public enum ReceivableFilter
{
    /// <summary>Not received yet: scheduled and pending, overdue included.</summary>
    Open,

    /// <summary>Pending past the due date.</summary>
    Overdue,

    /// <summary>Waiting for the customer, overdue included.</summary>
    Pending,

    /// <summary>Guaranteed by the acquirer or bank, not confirmed yet.</summary>
    Scheduled,

    Received,
    All,
}

public static class ReceivableFilters
{
    /// <summary>The filter's camelCase name ("open", "overdue"…), any case; never its number.</summary>
    public static bool TryParse(string? value, out ReceivableFilter filter) =>
        Accounts.Common.ApiNames.TryParse(value, out filter);
}
