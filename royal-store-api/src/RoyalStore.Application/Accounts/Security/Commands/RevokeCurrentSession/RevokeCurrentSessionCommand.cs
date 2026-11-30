using MediatR;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Security.Commands.RevokeCurrentSession;

/// <summary>Logout: closes the session the current token belongs to. A no-op without one.</summary>
public sealed record RevokeCurrentSessionCommand : IRequest<Result>;
