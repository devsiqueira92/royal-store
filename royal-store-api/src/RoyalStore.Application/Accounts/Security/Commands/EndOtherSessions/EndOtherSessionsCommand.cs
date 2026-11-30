using MediatR;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Security.Commands.EndOtherSessions;

/// <summary>Security tab — "Encerrar outras sessões". Returns the sessions left (the current one).</summary>
public sealed record EndOtherSessionsCommand : IRequest<Result<IReadOnlyList<UserSessionResponse>>>;
