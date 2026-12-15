using RoyalStore.Application.Dashboard.Queries.GetAtRiskCustomers;
using RoyalStore.Domain.Payments;
using RoyalStore.Domain.Sales;
using RoyalStore.Infrastructure.Customers;
using RoyalStore.Infrastructure.Tests.Persistence;

namespace RoyalStore.Infrastructure.Tests.Dashboard;

/// <summary>The at-risk customers card, read end to end on the production model.</summary>
public sealed class AtRiskCustomersTests(RoyalStoreDatabase database) : IClassFixture<RoyalStoreDatabase>
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 15, 0, 0, TimeSpan.Zero);

    private readonly Guid _tenant = Guid.NewGuid();

    [Fact]
    public async Task Lists_only_this_stores_active_at_risk_customers_most_valuable_first()
    {
        var pix = await AddPaymentMethodAsync(_tenant);

        var frequent = await database.AddCustomerAsync(_tenant, "Ana", null);
        foreach (var daysAgo in new[] { 100, 120, 150 })
            await AddSaleAsync(_tenant, frequent.Id, 50m, daysAgo, pix);      // F 3, gone 100 days

        var bigSpender = await database.AddCustomerAsync(_tenant, "Bruno", null);
        await AddSaleAsync(_tenant, bigSpender.Id, 1000m, daysAgo: 200, pix); // M 5, gone 200 days

        var recent = await database.AddCustomerAsync(_tenant, "Carla", null);
        foreach (var daysAgo in new[] { 10, 20, 30 })
            await AddSaleAsync(_tenant, recent.Id, 100m, daysAgo, pix);       // still buying

        var occasional = await database.AddCustomerAsync(_tenant, "Davi", null);
        await AddSaleAsync(_tenant, occasional.Id, 10m, daysAgo: 120, pix);   // lapsed but low value: regular

        var inactive = await database.AddCustomerAsync(_tenant, "Eva", null, active: false);
        foreach (var daysAgo in new[] { 100, 120, 150 })
            await AddSaleAsync(_tenant, inactive.Id, 50m, daysAgo, pix);      // would be at risk, but deactivated

        var otherStore = Guid.NewGuid();
        var otherPix = await AddPaymentMethodAsync(otherStore);
        var stranger = await database.AddCustomerAsync(otherStore, "Outra loja", null);
        await AddSaleAsync(otherStore, stranger.Id, 9000m, daysAgo: 100, otherPix);

        await using var context = database.Context(_tenant);
        var handler = new GetAtRiskCustomersQueryHandler(new CustomerPurchaseReader(context), new FixedTime(Now));

        var result = await handler.Handle(new GetAtRiskCustomersQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var response = result.Value;
        Assert.Equal(2, response.TotalCount);
        Assert.Equal(1150m, response.TotalSpentInWindow);
        Assert.Equal(["Bruno", "Ana"], response.Items.Select(i => i.Name));
        Assert.Equal(200, response.Items[0].DaysSinceLastPurchase);
        Assert.Equal(1, response.Items[0].PurchasesInWindow);
        Assert.Equal(100, response.Items[1].DaysSinceLastPurchase);
        Assert.Equal(3, response.Items[1].PurchasesInWindow);
        Assert.Equal(150m, response.Items[1].SpentInWindow);
    }

    [Fact]
    public async Task A_store_without_lapsed_customers_has_an_empty_list()
    {
        await using var context = database.Context(_tenant);
        var handler = new GetAtRiskCustomersQueryHandler(new CustomerPurchaseReader(context), new FixedTime(Now));

        var result = await handler.Handle(new GetAtRiskCustomersQuery(), CancellationToken.None);

        Assert.Equal(0, result.Value.TotalCount);
        Assert.Empty(result.Value.Items);
    }

    private async Task<Payment> AddPaymentMethodAsync(Guid tenant)
    {
        var method = Payment.Create(tenant, "Pix", PaymentMethodType.PixDynamic, 1).Value;
        await using var context = database.Context(tenant);
        context.Payments.Add(method);
        await context.SaveChangesAsync();
        return method;
    }

    private async Task AddSaleAsync(Guid tenant, Guid customerId, decimal total, int daysAgo, Payment method)
    {
        var soldAt = Now.UtcDateTime.AddDays(-daysAgo);
        var sale = Sale.Create(Guid.NewGuid(), tenant, null, null, customerId, total, 0, 0, 0, 0, total, 0, 0,
            FulfillmentMode.Pickup, "main", SaleAddress.Empty, null, soldAt, soldAt).Value;
        var payment = SalePayment.Create(Guid.NewGuid(), tenant, sale.Id, FiscalPaymentType.Other, total, method.Id).Value;
        Assert.True(sale.AddPayment(payment).IsSuccess);

        await using var context = database.Context(tenant);
        context.Sales.Add(sale);
        await context.SaveChangesAsync();
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
