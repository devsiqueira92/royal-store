using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Products;
using RoyalStore.Application.Products.DTOs;
using RoyalStore.Application.Products.Queries.GetProducts;
using RoyalStore.Application.Products.Queries.GetProductsSummary;
using static RoyalStore.Infrastructure.Tests.Fakes;

namespace RoyalStore.Infrastructure.Tests.Products;

/// <summary>The products list "stagnant" filter and its summary count: same window as the dashboard card.</summary>
/// <remarks>The predicate itself compares DateTimeOffset, which the SQLite test database cannot translate.</remarks>
public sealed class StagnantProductsFilterTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_list_filters_from_the_stagnant_window_only_when_asked(bool stagnant)
    {
        ProductsListFilter? filter = null;
        var repository = Fake<IProductRepository>((nameof(IProductRepository.GetPageAsync), args =>
        {
            filter = (ProductsListFilter)args[0]!;
            return Task.FromResult<IReadOnlyList<ProductListItemResponse>>([]);
        }));

        var result = await new GetProductsQueryHandler(repository, new FixedTime(Now))
            .Handle(new GetProductsQuery(null, null, Stagnant: stagnant), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(stagnant ? Now.UtcDateTime.AddDays(-StagnantProducts.DefaultDays) : null, filter!.StagnantSince);
    }

    [Fact]
    public async Task The_summary_counts_stagnant_products_over_the_same_window()
    {
        DateTime? since = null;
        var repository = Fake<IProductRepository>((nameof(IProductRepository.GetSummaryAsync), args =>
        {
            since = (DateTime)args[2]!;
            return Task.FromResult(new ProductsSummary(0m, 0m, 0m, 0, StagnantCount: 4));
        }));

        var result = await new GetProductsSummaryQueryHandler(repository, new FixedTime(Now))
            .Handle(new GetProductsSummaryQuery(null, null), CancellationToken.None);

        Assert.Equal(4, result.Value.StagnantCount);
        Assert.Equal(Now.UtcDateTime.AddDays(-StagnantProducts.DefaultDays), since);
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
