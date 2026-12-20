using MediatR;
using RoyalStore.Application.Purchases.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Purchases.Commands.ReceivePurchase;

/// <summary>Receives a draft: its items go into stock and their landed cost into each product's weighted
/// average cost, all or nothing (074 FR-008).</summary>
public sealed record ReceivePurchaseCommand(Guid Id, int Version) : IRequest<Result<PurchaseResponse>>;
