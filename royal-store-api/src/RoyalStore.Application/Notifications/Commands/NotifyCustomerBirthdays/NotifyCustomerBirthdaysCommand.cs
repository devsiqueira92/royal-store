using MediatR;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Notifications.Commands.NotifyCustomerBirthdays;

/// <summary>
/// Creates the birthday notifications of the current store that are still missing, for <paramref name="Today"/> and
/// the <paramref name="CatchUpDays"/> days before it, about the customers who accept to be phoned. Returns how many
/// were created. Dispatched only by the birthday worker, no endpoint.
/// </summary>
/// <param name="Today">The store's calendar day, never the UTC one.</param>
public sealed record NotifyCustomerBirthdaysCommand(DateOnly Today, int CatchUpDays = 0) : IRequest<Result<int>>;
