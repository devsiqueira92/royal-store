using MediatR;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Deletion.Commands.PurgeAccount;

/// <summary>Executes one due deletion request. Dispatched only by the purge worker — no endpoint.</summary>
public sealed record PurgeAccountCommand(Guid DeletionRequestId) : IRequest<Result>;
