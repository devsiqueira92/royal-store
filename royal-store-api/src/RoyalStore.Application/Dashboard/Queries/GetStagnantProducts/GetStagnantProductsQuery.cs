using MediatR;
using RoyalStore.Application.Dashboard.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Dashboard.Queries.GetStagnantProducts;

/// <summary>Products with stock and no sale in the last <paramref name="Days"/> days (home page).</summary>
public sealed record GetStagnantProductsQuery(int Days = GetStagnantProductsQuery.DefaultDays, int Take = GetStagnantProductsQuery.DefaultTake)
    : IRequest<Result<StagnantProductsResponse>>
{
    public const int DefaultDays = Products.StagnantProducts.DefaultDays;
    public const int DefaultTake = 6;
    public const int MinDays = 7;
    public const int MaxDays = 365;
    public const int MaxTake = 50;
}
