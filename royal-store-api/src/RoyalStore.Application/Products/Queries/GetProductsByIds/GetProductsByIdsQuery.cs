using MediatR;
using RoyalStore.Application.Products.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Products.Queries.GetProductsByIds;

/// <summary>Full products for a known set of ids (label printing); ids not found are left out.</summary>
public record GetProductsByIdsQuery(IReadOnlyList<Guid> Ids)
    : IRequest<Result<IReadOnlyList<ProductResponse>>>;
