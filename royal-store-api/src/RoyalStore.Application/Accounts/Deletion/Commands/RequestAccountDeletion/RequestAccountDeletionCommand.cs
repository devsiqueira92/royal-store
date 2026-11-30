using MediatR;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Deletion.Commands.RequestAccountDeletion;

/// <summary>
/// Privacy tab — "Excluir minha conta". Confirmed with the user's password. An admin deletes the
/// whole store; anyone else deletes only their own account. Data is erased after the grace period.
/// </summary>
public sealed record RequestAccountDeletionCommand(string Password) : IRequest<Result<AccountDeletionResponse>>;
