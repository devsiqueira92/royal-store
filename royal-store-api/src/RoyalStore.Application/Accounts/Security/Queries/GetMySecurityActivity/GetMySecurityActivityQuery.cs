using MediatR;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Security.Queries.GetMySecurityActivity;

/// <summary>Security tab — the signed-in user's latest security events, newest first.</summary>
public sealed record GetMySecurityActivityQuery(int Limit = GetMySecurityActivityQuery.DefaultLimit)
    : IRequest<Result<IReadOnlyList<SecurityEventResponse>>>
{
    public const int DefaultLimit = 20;
    public const int MaxLimit = 100;
}
