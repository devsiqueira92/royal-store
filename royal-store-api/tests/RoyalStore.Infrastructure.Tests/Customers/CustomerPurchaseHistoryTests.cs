using RoyalStore.Application.Customers.Queries.GetCustomerPurchaseHistory;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Payments;
using RoyalStore.Domain.Sales;
using RoyalStore.Infrastructure.Customers;
using RoyalStore.Infrastructure.Tests.Persistence;

namespace RoyalStore.Infrastructure.Tests.Customers;

/// <summary>The purchases section of the customer details, read end to end on the production model.</summary>
public sealed class CustomerPurchaseHistoryTests(RoyalStoreDatabase database) : IClassFixture<RoyalStoreDatabase>
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 15, 0, 0, TimeSpan.Zero);

    private readonly Guid _tenant = Guid.NewGuid();

    private async Task<Result<Application.Customers.DTOs.CustomerPurchaseHistoryResponse>> QueryAsync(
        Guid customerId, int take = 10)
    {
        await using var context = database.Context(_tenant);
        var handler = new GetCustomerPurchaseHistoryQueryHandler(new CustomerPurchaseReader(context), new FixedTime(Now));
        return await handler.Handle(new GetCustomerPurchaseHistoryQuery(customerId, take), CancellationToken.None);
    }

    private async Task<Payment> AddPaymentMethodAsync(Guid tenant, string name, PaymentMethodType type)
    {
        var method = Payment.Create(tenant, name, type, 1).Value;
        await using var context = database.Context(tenant);
        context.Payments.Add(method);
        await context.SaveChangesAsync();
        return method;
    }

    private async Task<Guid> AddSaleAsync(Guid tenant, Guid? customerId, decimal total, int daysAgo, Payment method)
    {
        var soldAt = Now.UtcDateTime.AddDays(-daysAgo);
        var sale = Sale.Create(Guid.NewGuid(), tenant, null, null, customerId, total, 0, 0, 0, 0, total, 0, 0,
            FulfillmentMode.Pickup, "main", SaleAddress.Empty, null, soldAt, soldAt).Value;
        var payment = SalePayment.Create(Guid.NewGuid(), tenant, sale.Id, FiscalPaymentType.Other, total, method.Id).Value;
        Assert.True(sale.AddPayment(payment).IsSuccess);

        await using var context = database.Context(tenant);
        context.Sales.Add(sale);
        await context.SaveChangesAsync();
        return sale.Id;
    }

    [Fact]
    public async Task Another_stores_customer_is_not_found()
    {
        var stranger = await database.AddCustomerAsync(Guid.NewGuid(), "Outra loja", null);

        var result = await QueryAsync(stranger.Id);

        Assert.True(result.IsFailure);
        Assert.Equal("customer.not_found", result.Error.Code);
    }

    [Fact]
    public async Task A_customer_without_sales_has_no_purchases()
    {
        var customer = await database.AddCustomerAsync(_tenant, "Sem compras", null);

        var result = await QueryAsync(customer.Id);

        Assert.True(result.IsSuccess);
        Assert.Equal("noPurchases", result.Value.Rfm.Segment);
        Assert.Equal(0, result.Value.Rfm.PurchaseCount);
        Assert.Null(result.Value.Rfm.DaysSinceLastPurchase);
        Assert.Empty(result.Value.RecentPurchases);
    }

    [Fact]
    public async Task Totals_scores_and_latest_sales_of_the_customer_in_this_store()
    {
        var pix = await AddPaymentMethodAsync(_tenant, "Pix da loja", PaymentMethodType.PixDynamic);
        var customer = await database.AddCustomerAsync(_tenant, "Maria", null);
        var other = await database.AddCustomerAsync(_tenant, "João", null);

        var newest = await AddSaleAsync(_tenant, customer.Id, 100m, daysAgo: 10, pix);
        var middle = await AddSaleAsync(_tenant, customer.Id, 50m, daysAgo: 40, pix);
        await AddSaleAsync(_tenant, customer.Id, 30m, daysAgo: 400, pix);        // outside the 12-month window
        await AddSaleAsync(_tenant, other.Id, 300m, daysAgo: 5, pix);             // another buyer of the store
        await AddSaleAsync(_tenant, null, 999m, daysAgo: 1, pix);                 // walk-in sale, no customer

        var otherStore = Guid.NewGuid();
        var otherPix = await AddPaymentMethodAsync(otherStore, "Pix", PaymentMethodType.PixDynamic);
        await AddSaleAsync(otherStore, customer.Id, 1000m, daysAgo: 1, otherPix); // never counted here

        var result = await QueryAsync(customer.Id, take: 2);

        Assert.True(result.IsSuccess);
        var rfm = result.Value.Rfm;
        Assert.Equal(3, rfm.PurchaseCount);
        Assert.Equal(180m, rfm.TotalSpent);
        Assert.Equal(60m, rfm.AverageTicket);
        Assert.Equal(10, rfm.DaysSinceLastPurchase);
        Assert.Equal(2, rfm.PurchasesLast12Months);
        Assert.Equal(150m, rfm.SpentLast12Months);
        Assert.Equal(5, rfm.RecencyScore);
        Assert.Equal(2, rfm.FrequencyScore);
        Assert.Equal(2, rfm.MonetaryScore);   // 150 against a store average of (150 + 300) / 2
        Assert.Equal("regular", rfm.Segment);

        Assert.Equal([newest, middle], result.Value.RecentPurchases.Select(p => p.SaleId));
        var payment = Assert.Single(result.Value.RecentPurchases[0].Payments);
        Assert.Equal("Pix da loja", payment.Name);
        Assert.Equal(PaymentMethodType.PixDynamic, payment.PaymentMethod);
        Assert.Equal(100m, payment.Amount);
    }

    [Fact]
    public async Task Take_zero_returns_the_segment_without_sales()
    {
        var pix = await AddPaymentMethodAsync(_tenant, "Pix", PaymentMethodType.PixDynamic);
        var customer = await database.AddCustomerAsync(_tenant, "Ana", null);
        await AddSaleAsync(_tenant, customer.Id, 80m, daysAgo: 3, pix);

        var result = await QueryAsync(customer.Id, take: 0);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value.Rfm.PurchaseCount);
        Assert.Equal("new", result.Value.Rfm.Segment);
        Assert.Empty(result.Value.RecentPurchases);
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
