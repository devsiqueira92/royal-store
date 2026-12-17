using MediatR;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Products.Commands.DeleteProduct;

/// <summary>Hard delete: the product, its variants, photos and prices leave the database. Sales keep their snapshot.</summary>
public record DeleteProductCommand(Guid Id) : IRequest<Result>;
