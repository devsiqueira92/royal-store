using MediatR;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Security.Queries.GetMySessions;

/// <summary>Security tab — the signed-in user's active sessions, current one flagged.</summary>
public sealed record GetMySessionsQuery : IRequest<Result<IReadOnlyList<UserSessionResponse>>>;
