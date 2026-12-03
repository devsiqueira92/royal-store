using MediatR;
using RoyalStore.Application.Products.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Products.Commands.SetDefaultPrice;

/// <summary>
/// Sets a product's price on the store's default list and recalculates its prices on the lists whose
/// percentage rule is based on that list. Everything else about the product stays as it is.
/// </summary>
public record SetDefaultPriceCommand(Guid ProductId, decimal SalePrice) : IRequest<Result<ProductResponse>>;
