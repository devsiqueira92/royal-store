using MediatR;
using RoyalStore.Application.Dashboard.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Dashboard.Queries.GetAtRiskCustomers;

/// <summary>Customers in the RFM "at risk" segment, the most valuable first (home page).</summary>
public sealed record GetAtRiskCustomersQuery(int Take = GetAtRiskCustomersQuery.DefaultTake)
    : IRequest<Result<AtRiskCustomersResponse>>
{
    public const int DefaultTake = 6;
    public const int MaxTake = 50;
}
