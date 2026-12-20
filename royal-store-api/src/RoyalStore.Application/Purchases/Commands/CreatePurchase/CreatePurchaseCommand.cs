using MediatR;
using RoyalStore.Application.Purchases.Common;
using RoyalStore.Application.Purchases.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Purchases.Commands.CreatePurchase;

/// <summary>Registers a draft purchase (074 US1). Stock and cost change only when it is received.</summary>
public sealed record CreatePurchaseCommand(
    Guid? SupplierId,
    DateOnly PurchaseDate,
    string? InvoiceNumber,
    decimal Freight,
    decimal Discount,
    string? Notes,
    IReadOnlyList<PurchaseItemInput> Items) : IRequest<Result<PurchaseResponse>>;
