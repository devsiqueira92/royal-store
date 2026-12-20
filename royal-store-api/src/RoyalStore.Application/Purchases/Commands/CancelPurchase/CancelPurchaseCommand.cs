using MediatR;
using RoyalStore.Application.Purchases.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Purchases.Commands.CancelPurchase;

/// <summary>Cancels a draft, or a received purchase by taking its items back out of stock and out of the
/// average cost, all or nothing (074 US3, FR-009, FR-011).</summary>
public sealed record CancelPurchaseCommand(Guid Id, int Version) : IRequest<Result<PurchaseResponse>>;
