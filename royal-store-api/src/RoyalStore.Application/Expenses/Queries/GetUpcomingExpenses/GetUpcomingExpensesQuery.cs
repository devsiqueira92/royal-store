using MediatR;
using RoyalStore.Application.Expenses.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Expenses.Queries.GetUpcomingExpenses;

/// <summary>Payables overdue or due within <paramref name="Days"/> days, most urgent first (home page).</summary>
public sealed record GetUpcomingExpensesQuery(int Days = GetUpcomingExpensesQuery.DefaultDays, int Take = GetUpcomingExpensesQuery.DefaultTake)
    : IRequest<Result<UpcomingExpensesResponse>>
{
    public const int DefaultDays = 7;
    public const int DefaultTake = 6;
    public const int MaxDays = 90;
    public const int MaxTake = 50;
}
