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
            "5102", "00", "01", isSelectiveTax: false, isDefault: true).Value;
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
        return (new GetPosProductsQueryHandler(repository, Fake<IIbptTaxRepository>(), TimeProvider.System), calls);
    }

    /// <summary>The rows the repository's projection reads for <paramref name="product"/>.</summary>
    private static PosProductRow[] Rows(Product product) =>
        [.. product.Variants.Select(v => new PosProductRow(
            new PosProductsCursor("a", product.Id, v.Size!, v.Id),
            product.Id, v.Id, product.Name, product.Category.Name, product.Category.Color, v.Color, v.Barcode,
            v.Sku ?? product.Sku, product.DefaultSalePrice, null, v.Size, product.StockTrack, v.StockQuantity,
            product.Origin, product.Type, product.Ncm, product.ResolveFiscalProfile().Value))];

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

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Fact]
    public async Task Ibpt_rates_are_looked_up_by_the_stores_calendar_day()
    {
        // 23:30 in São Paulo on Dec 31 is already Jan 1 in UTC.
        var rows = Rows(CreateProduct("A", false, ("U", null)));
        List<object?[]> ibptCalls = [];
        var ibpt = Fake<IIbptTaxRepository>((nameof(IIbptTaxRepository.GetCurrentByCodesAsync), args =>
        {
            ibptCalls.Add(args);
            return Task.FromResult<IReadOnlyDictionary<string, RoyalStore.Domain.Fiscal.IbptTax>>(
                new Dictionary<string, RoyalStore.Domain.Fiscal.IbptTax>());
        }));
        var repository = Fake<IProductRepository>((nameof(IProductRepository.GetPosPageAsync), _ =>
            Task.FromResult<IReadOnlyList<PosProductRow>>(rows)));
        var handler = new GetPosProductsQueryHandler(repository, ibpt,
            new FixedTime(new DateTimeOffset(2026, 12, 31, 23, 30, 0, TimeSpan.FromHours(-3))));

        await handler.Handle(new GetPosProductsQuery(null), CancellationToken.None);

        Assert.Equal(new DateOnly(2026, 12, 31), ibptCalls.Single()[1]);
    }

    [Fact]
    public void A_search_longer_than_the_limit_is_refused()
    {
        var validator = new GetPosProductsValidator();

        Assert.False(validator.Validate(new GetPosProductsQuery(null,
            Search: new string('a', GetPosProductsValidator.MaxSearchLength + 1))).IsValid);
        Assert.True(validator.Validate(new GetPosProductsQuery(null,
            Search: new string('a', GetPosProductsValidator.MaxSearchLength))).IsValid);
    }
}
