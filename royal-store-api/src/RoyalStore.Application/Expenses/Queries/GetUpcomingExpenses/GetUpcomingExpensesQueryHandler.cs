using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Expenses.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Expenses;

namespace RoyalStore.Application.Expenses.Queries.GetUpcomingExpenses;

public sealed class GetUpcomingExpensesQueryHandler(
    IExpenseRepository expenseRepository,
    IExpenseCategoryRepository categoryRepository)
    : IRequestHandler<GetUpcomingExpensesQuery, Result<UpcomingExpensesResponse>>
{
    public async Task<Result<UpcomingExpensesResponse>> Handle(
        GetUpcomingExpensesQuery query, CancellationToken cancellationToken)
    {
        // Same "today" as the month list and the cash-flow projection, so the figures agree.
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var days = Math.Clamp(query.Days, 0, GetUpcomingExpensesQuery.MaxDays);
        var take = Math.Clamp(query.Take, 1, GetUpcomingExpensesQuery.MaxTake);
        var horizon = today.AddDays(days);

        var unsettled = await expenseRepository.GetUnsettledAsync(cancellationToken);

        var due = unsettled
            .Where(e => e.RemainingBalance > 0 && e.DueDate <= horizon)
            .OrderBy(e => e.DueDate)
            .ThenByDescending(e => e.RemainingBalance)
            .ToList();

        var overdue = due.Where(e => e.IsOverdue(today)).ToList();
        var dueSoon = due.Where(e => !e.IsOverdue(today)).ToList();

        var categoryById = (await categoryRepository.GetAllAsync(ct: cancellationToken)).ToDictionary(c => c.Id);

        var items = due
            .Take(take)
            .Select(e => ExpenseListItemResponse.From(e, ResolveCategory(categoryById, e), today))
            .ToList();

        return new UpcomingExpensesResponse(
            days,
            overdue.Count,
            overdue.Sum(e => e.RemainingBalance),
            dueSoon.Count,
            dueSoon.Sum(e => e.RemainingBalance),
            items);
    }

    private static ExpenseCategorySummary ResolveCategory(
        IReadOnlyDictionary<Guid, ExpenseCategory> categoryById, Expense expense) =>
        categoryById.TryGetValue(expense.ExpenseCategoryId, out var category)
            ? ExpenseCategorySummary.From(category)
            : new ExpenseCategorySummary(expense.ExpenseCategoryId, string.Empty, null);
}
