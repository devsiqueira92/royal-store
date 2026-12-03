using MediatR;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Products.Commands.SetDefaultPrices;

/// <summary>A product's new price on the store's default list.</summary>
public record ProductDefaultPrice(Guid ProductId, decimal SalePrice);

/// <summary>
/// Sets the price of one or more products on the store's default list and recalculates their prices on the
/// lists whose percentage rule is based on that list. Everything else about the products stays as it is.
/// Either every product is repriced or none is.
/// </summary>
public record SetDefaultPricesCommand(IReadOnlyList<ProductDefaultPrice> Prices) : IRequest<Result>;
