using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Products.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Products.Queries.GetProductsByIds;

public sealed class GetProductsByIdsQueryHandler(IProductRepository productRepository)
    : IRequestHandler<GetProductsByIdsQuery, Result<IReadOnlyList<ProductResponse>>>
{
    public async Task<Result<IReadOnlyList<ProductResponse>>> Handle(
        GetProductsByIdsQuery request,
        CancellationToken cancellationToken)
    {
        var products = await productRepository.GetByIdsAsync(request.Ids.Distinct().ToList(), cancellationToken);
        IReadOnlyList<ProductResponse> response = products.Select(ProductResponse.From).ToList();
        return Result<IReadOnlyList<ProductResponse>>.Success(response);
    }
}
