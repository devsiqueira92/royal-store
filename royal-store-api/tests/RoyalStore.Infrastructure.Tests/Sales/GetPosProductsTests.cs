using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Common.Pagination;
using RoyalStore.Application.Sales.Queries.GetPosProducts;
using RoyalStore.Domain.Catalog;
using static RoyalStore.Infrastructure.Tests.Fakes;

namespace RoyalStore.Infrastructure.Tests.Sales;

public sealed class GetPosProductsTests
{
    private static readonly Guid Tenant = Guid.NewGuid();

    private static Product CreateProduct(string sku, bool stockTrack, params (string Size, decimal? Stock)[] variants)
    {
        var list = PriceList.SeedDefaults(Tenant)[0];
        var template = TaxProfileTemplate.Create(Tenant, "Padrão", null, ItemType.Product,
            "5102", "00", "01", "01", isSelectiveTax: false, isDefault: true).Value;
        var product = Product.CreateProduct(
            Tenant, Guid.NewGuid(), sku, sku, stockTrack, [new(list.Id, 100m, null)], [list],
            10m, null, "UN", "61091000", null, "0", null, null, null, null, null,
            template, overrideTaxProfile: false, null, null, null, null, null).Value;
        // EF fills the navigation when the repository loads the product.
        typeof(Product).GetProperty(nameof(Product.Category))!
            .SetValue(product, Category.Create(Tenant, "Roupas", null, null).Value);

        foreach (var (size, stock) in variants)
            Assert.True(product.AddVariant(
                Tenant, size, null, null, $"{sku}-{size}", $"789-{sku}-{size}", stock, stockTrack ? 0m : null).IsSuccess);

        return product;
    }

    private static (GetPosProductsQueryHandler Handler, List<object?[]> Calls) CreateHandler(
        params IReadOnlyList<PosProductRow> rows)
    {
        List<object?[]> calls = [];
        var repository = Fake<IProductRepository>((nameof(IProductRepository.GetPosPageAsync), args =>
        {
            calls.Add(args);
            return Task.FromResult<IReadOnlyList<PosProductRow>>([.. rows.Take((int)args[2]!)]);
        }));
        return (new GetPosProductsQueryHandler(repository, Fake<IIbptTaxRepository>()), calls);
    }

    private static PosProductRow[] Rows(Product product) =>
        [.. product.Variants.Select(v =>
            new PosProductRow(new PosProductsCursor("a", product.Id, v.Size!, v.Id), product, v))];

    [Fact]
    public async Task The_next_page_starts_after_the_last_variant_returned()
    {
        var rows = Rows(CreateProduct("A", true, ("G", 1m), ("M", 0m), ("P", 2m)));
        var (handler, calls) = CreateHandler(rows);

        var first = (await handler.Handle(
            new GetPosProductsQuery(null, Page: new PageRequest(PageSize: 2)), CancellationToken.None)).Value;
        await handler.Handle(
            new GetPosProductsQuery(null, Page: new PageRequest(first.NextCursor, 2)), CancellationToken.None);

        Assert.Equal(["A-G", "A-M"], first.Items.Select(p => p.Sku));
        Assert.Equal([false, true], first.Items.Select(p => p.SoldOut));
        Assert.True(first.HasMore);
        Assert.Null(calls[0][1]);
        Assert.Equal(rows[1].Key, calls[1][1]);
    }

    [Fact]
    public async Task Filters_reach_the_database_and_a_blank_search_is_no_search()
    {
        var category = Guid.NewGuid();
        var (handler, calls) = CreateHandler();

        await handler.Handle(new GetPosProductsQuery(category, true, " Calça-01 "), CancellationToken.None);
        await handler.Handle(new GetPosProductsQuery(null, Search: "  "), CancellationToken.None);

        Assert.Equal(new PosProductsFilter(category, true, new PosProductsSearch("calca01", "calça-01")), calls[0][0]);
        Assert.Equal(new PosProductsFilter(), calls[1][0]);
    }

    [Theory]
    [InlineData("not a cursor")]
    [InlineData("e30")] // {}: well formed, but not a key of this list.
    public async Task A_cursor_of_another_list_is_refused(string cursor)
    {
        var (handler, calls) = CreateHandler();

        var result = await handler.Handle(
            new GetPosProductsQuery(null, Page: new PageRequest(cursor)), CancellationToken.None);

        Assert.Equal(PaginationErrors.InvalidCursor, result.Error);
        Assert.Empty(calls);
    }
}
