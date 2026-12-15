using RoyalStore.Domain.Customers;

namespace RoyalStore.Infrastructure.Tests.Customers;

public sealed class CustomerRfmTests
{
    [Fact]
    public void A_customer_who_never_bought_has_no_scores()
    {
        Assert.Equal(CustomerRfm.NoPurchases, CustomerRfm.Calculate(null, 0, 0m, 100m));
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(30, 5)]
    [InlineData(31, 4)]
    [InlineData(90, 3)]
    [InlineData(180, 2)]
    [InlineData(181, 1)]
    public void Recency_score_follows_days_since_last_purchase(int days, int expected)
    {
        Assert.Equal(expected, CustomerRfm.Calculate(days, 1, 100m, 100m).RecencyScore);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 3)]
    [InlineData(6, 4)]
    [InlineData(12, 5)]
    public void Frequency_score_follows_purchases_in_the_window(int purchases, int expected)
    {
        Assert.Equal(expected, CustomerRfm.Calculate(10, purchases, 100m, 100m).FrequencyScore);
    }

    [Theory]
    [InlineData(0, 100, 1)]
    [InlineData(39, 100, 1)]
    [InlineData(40, 100, 2)]
    [InlineData(75, 100, 3)]
    [InlineData(125, 100, 4)]
    [InlineData(200, 100, 5)]
    [InlineData(50, 0, 1)]
    public void Monetary_score_is_relative_to_the_store_average(decimal spent, decimal storeAverage, int expected)
    {
        Assert.Equal(expected, CustomerRfm.Calculate(10, 1, spent, storeAverage).MonetaryScore);
    }

    [Theory]
    [InlineData(10, 12, 300, RfmSegment.Champion)]
    [InlineData(70, 6, 50, RfmSegment.Loyal)]
    [InlineData(5, 1, 50, RfmSegment.New)]
    [InlineData(120, 3, 50, RfmSegment.AtRisk)]
    [InlineData(120, 1, 300, RfmSegment.AtRisk)]
    [InlineData(400, 0, 0, RfmSegment.Lost)]
    [InlineData(45, 2, 100, RfmSegment.Regular)]
    public void Segment_reads_the_three_scores(int days, int purchases, decimal spent, RfmSegment expected)
    {
        Assert.Equal(expected, CustomerRfm.Calculate(days, purchases, spent, 100m).Segment);
    }
}
