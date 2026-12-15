namespace RoyalStore.Application.Expenses.DTOs;

/// <summary>
/// Bills still owed that are overdue or fall due within <see cref="Days"/> days. Amounts are what is
/// still OWED (remaining balance), so a partly settled bill does not overstate what has to leave.
/// <see cref="Items"/> holds the most urgent ones only; the counts and totals cover every bill.
/// </summary>
public sealed record UpcomingExpensesResponse(
    int Days,
    int OverdueCount,
    decimal OverdueAmount,
    int DueSoonCount,
    decimal DueSoonAmount,
    IReadOnlyList<ExpenseListItemResponse> Items);
