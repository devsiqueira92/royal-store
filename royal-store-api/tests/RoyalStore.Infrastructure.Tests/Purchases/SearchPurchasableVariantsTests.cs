using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Purchases.Queries.SearchPurchasableVariants;
using static RoyalStore.Infrastructure.Tests.Fakes;

namespace RoyalStore.Infrastructure.Tests.Purchases;

/// <summary>074: the purchase form's variant search labels each variant like the catalog does.</summary>
public sealed class SearchPurchasableVariantsTests
{
    [Fact]
    public async Task Labels_join_size_color_and_option_or_fall_back_to_the_product_name()
    {
        PurchasableVariantRow Row(string? size, string? color, string? option) =>
            new(Guid.NewGuid(), Guid.NewGuid(), "Camiseta", size, color, option, "CAM-01", null, true, 3m, 12.5m);

        var repository = Fake<IProductRepository>(("SearchPurchasableVariantsAsync",
            _ => Task.FromResult<IReadOnlyList<PurchasableVariantRow>>(
                [Row("M", " Azul ", null), Row(null, null, null), Row(" ", null, "Kit")])));

        var result = await new SearchPurchasableVariantsQueryHandler(repository)
            .Handle(new SearchPurchasableVariantsQuery("cam"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(["M / Azul", "Camiseta", "Kit"], result.Value.Select(v => v.VariantLabel));
        Assert.All(result.Value, v => Assert.Equal(12.5m, v.CurrentCost));
    }

    [Fact]
    public async Task A_blank_search_lists_without_a_filter_and_a_term_is_normalized()
    {
        var searches = new List<PurchasableVariantsSearch?>();
        var repository = Fake<IProductRepository>(("SearchPurchasableVariantsAsync", args =>
        {
            searches.Add((PurchasableVariantsSearch?)args[0]);
            return Task.FromResult<IReadOnlyList<PurchasableVariantRow>>([]);
        }));
        var handler = new SearchPurchasableVariantsQueryHandler(repository);

        await handler.Handle(new SearchPurchasableVariantsQuery("   "), CancellationToken.None);
        await handler.Handle(new SearchPurchasableVariantsQuery(" Camisão "), CancellationToken.None);

        Assert.Null(searches[0]);
        Assert.NotNull(searches[1]);
        Assert.Equal("camisão", searches[1]!.Barcode);
        Assert.DoesNotContain(' ', searches[1]!.Normalized);
    }
}
