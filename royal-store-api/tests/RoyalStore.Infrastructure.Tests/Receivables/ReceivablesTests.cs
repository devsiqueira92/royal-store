using RoyalStore.Application.Receivables;
using RoyalStore.Application.Receivables.Commands.ReceiveReceivable;
using RoyalStore.Application.Receivables.Commands.ReverseReceivable;
using RoyalStore.Application.Receivables.DTOs;
using RoyalStore.Application.Receivables.Queries.GetReceivables;
using RoyalStore.Domain.Expenses;
using RoyalStore.Domain.Payments;
using RoyalStore.Domain.Sales;
using RoyalStore.Infrastructure.Persistence.Repositories;
using RoyalStore.Infrastructure.Tests.Persistence;

namespace RoyalStore.Infrastructure.Tests.Receivables;

/// <summary>The accounts receivable, read and settled end to end on the production model.</summary>
public sealed class ReceivablesTests(RoyalStoreDatabase database) : IClassFixture<RoyalStoreDatabase>
{
    /// <summary>Noon in São Paulo: the store's day is the UTC one.</summary>
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 15, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now.UtcDateTime);

    private readonly Guid _tenant = Guid.NewGuid();

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private async Task<T> AddAsync<T>(T entity) where T : class
    {
        await using var context = database.Context(_tenant);
        context.Add(entity);
        await context.SaveChangesAsync();
        return entity;
    }

    /// <summary>A sale of <paramref name="installments"/> installments, the first due D+<paramref name="first"/>
    /// counted from <paramref name="soldDaysAgo"/> days ago.</summary>
    private async Task AddSaleAsync(Payment method, decimal total, int installments, int soldDaysAgo,
        string? customer = null)
    {
        var soldAt = Now.UtcDateTime.AddDays(-soldDaysAgo);
        var sale = Sale.Create(Guid.NewGuid(), _tenant, null, null, null, total, 0, 0, 0, 0, total, 0, 0,
            FulfillmentMode.Pickup, "main", SaleAddress.Empty,
            customer is null ? null : new SaleCustomerSnapshot(customer, string.Empty), soldAt, soldAt).Value;
        var payment = SalePayment.Create(Guid.NewGuid(), _tenant, sale.Id, FiscalPaymentType.Other, total, method.Id,
            new PaymentCardDetails(null, null, installments), method.FeesFor(null, installments),
            SalePaymentSettlement.Of(method, DateOnly.FromDateTime(soldAt))).Value;
        Assert.True(sale.AddPayment(payment).IsSuccess);
        await AddAsync(sale);
    }

    private async Task<ReceivablePageResponse> QueryAsync(ReceivableFilter filter = ReceivableFilter.Open,
        string? search = null)
    {
        await using var context = database.Context(_tenant);
        var handler = new GetReceivablesQueryHandler(new ReceivableRepository(context), new PaymentRepository(context),
            new FixedTime(Now));
        var result = await handler.Handle(new GetReceivablesQuery(filter, Search: search), CancellationToken.None);
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    private async Task<RoyalStore.Domain.Common.Result> ReceiveAsync(Guid id, decimal amount, Guid accountId)
    {
        await using var context = database.Context(_tenant);
        var handler = new ReceiveReceivableCommandHandler(new ReceivableRepository(context),
            new FinancialAccountRepository(context), context, new FixedTime(Now));
        return await handler.Handle(new ReceiveReceivableCommand(id, Today, amount, accountId), CancellationToken.None);
    }

    [Fact]
    public async Task Open_installments_come_by_due_date_with_their_late_charges_and_summary()
    {
        var slip = await AddAsync(Payment.Create(_tenant, "Boleto", PaymentMethodType.BankSlip, 3, fees:
        [
            new PaymentFeeSpec(PaymentFeeType.LateFine, FeeValueType.Percentage, 2m),
            new PaymentFeeSpec(PaymentFeeType.LateInterest, FeeValueType.Percentage, 1m, Period: FeePeriod.Daily),
        ], settlement: new SettlementTerms(30, 30)).Value);
        var card = await AddAsync(Payment.Create(_tenant, "Crédito", PaymentMethodType.CreditCard, 3,
            fees: [new PaymentFeeSpec(PaymentFeeType.Acquirer, FeeValueType.Percentage, 5m)],
            settlement: new SettlementTerms(30, 30)).Value);

        await AddSaleAsync(slip, 200m, 2, soldDaysAgo: 35, customer: "Maria");  // due 5 days ago and in 25
        await AddSaleAsync(card, 100m, 1, soldDaysAgo: 10);                    // due in 20, guaranteed

        var page = await QueryAsync();

        Assert.Equal(3, page.TotalCount);
        var overdue = page.Items[0];
        Assert.Equal(("Maria", "Boleto", 1, 2, true, 5, "pending"),
            (overdue.CustomerName, overdue.PaymentName, overdue.Installment, overdue.InstallmentCount,
                overdue.IsOverdue, overdue.DaysOverdue, overdue.Status));
        Assert.Equal(7m, overdue.LateCharge); // 2% of 100 + 1% a day for 5 days
        Assert.Equal(["pending", "scheduled", "pending"], page.Items.Select(i => i.Status));
        Assert.All(page.Items.Skip(1), i => Assert.Equal(0m, i.LateCharge));

        Assert.Equal(new ReceivableSummaryResponse(100m, 1, 100m, 1, 95m, 1, 0m, 0), page.Summary);
        Assert.Single((await QueryAsync(ReceivableFilter.Overdue)).Items);
        Assert.Single((await QueryAsync(ReceivableFilter.Scheduled)).Items);
    }

    [Fact]
    public async Task Receiving_moves_the_installment_to_received_and_a_reversal_brings_it_back()
    {
        var slip = await AddAsync(Payment.Create(_tenant, "Crediário", PaymentMethodType.StoreCard, 1,
            settlement: new SettlementTerms(10, 0)).Value);
        var account = await AddAsync(FinancialAccount.Create(_tenant, "Caixa", FinancialAccountType.Cash).Value);
        await AddSaleAsync(slip, 80m, 1, soldDaysAgo: 2);

        var id = Assert.Single((await QueryAsync()).Items).Id;

        Assert.True((await ReceiveAsync(id, 80m, account.Id)).IsSuccess);
        Assert.Equal("receivable.already_received", (await ReceiveAsync(id, 80m, account.Id)).Error.Code);

        Assert.Empty((await QueryAsync()).Items);
        var received = Assert.Single((await QueryAsync(ReceivableFilter.Received)).Items);
        Assert.Equal(("received", Today, 80m, "Caixa"),
            (received.Status, received.ReceivedOn, received.ReceivedAmount, received.FinancialAccountName));
        Assert.Equal((80m, 1), ((await QueryAsync()).Summary.ReceivedThisMonthAmount, (await QueryAsync()).Summary.ReceivedThisMonthCount));

        await using (var context = database.Context(_tenant))
        {
            var reversed = await new ReverseReceivableCommandHandler(new ReceivableRepository(context), context)
                .Handle(new ReverseReceivableCommand(id), CancellationToken.None);
            Assert.True(reversed.IsSuccess);
        }

        Assert.Equal("pending", Assert.Single((await QueryAsync()).Items).Status);
    }

    [Fact]
    public async Task Another_stores_installments_are_neither_listed_nor_received()
    {
        var method = await AddAsync(Payment.Create(_tenant, "Boleto", PaymentMethodType.BankSlip, 1,
            settlement: new SettlementTerms(30, 0)).Value);
        await AddSaleAsync(method, 50m, 1, soldDaysAgo: 0);
        var id = Assert.Single((await QueryAsync()).Items).Id;

        await using var context = database.Context(Guid.NewGuid());
        var page = await new GetReceivablesQueryHandler(new ReceivableRepository(context),
                new PaymentRepository(context), new FixedTime(Now))
            .Handle(new GetReceivablesQuery(), CancellationToken.None);
        Assert.Empty(page.Value.Items);
        Assert.Equal(ReceivableSummaryResponse.Empty, page.Value.Summary);

        var received = await new ReceiveReceivableCommandHandler(new ReceivableRepository(context),
                new FinancialAccountRepository(context), context, new FixedTime(Now))
            .Handle(new ReceiveReceivableCommand(id, Today, 50m, Guid.NewGuid()), CancellationToken.None);
        Assert.Equal("receivable.not_found", received.Error.Code);
    }
}
