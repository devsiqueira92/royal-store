using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Common.Pagination;
using RoyalStore.Application.DTOs;
using RoyalStore.Application.Sales.DTOs;
using RoyalStore.Application.Sales.Queries.GetCashShiftMovements;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Payments;
using RoyalStore.Domain.Sales;
using RoyalStore.Infrastructure.Persistence.Repositories;
using RoyalStore.Infrastructure.Tests.Persistence;
using static RoyalStore.Infrastructure.Tests.Fakes;

namespace RoyalStore.Infrastructure.Tests.Sales;

/// <summary>A shift's movements, newest first and one page at a time, and its details totals summed by the
/// database. SQLite cannot run the row-value keyset, so pages after the first are covered at the handler.</summary>
public sealed class CashShiftMovementsTests(RoyalStoreDatabase database) : IClassFixture<RoyalStoreDatabase>
{
    private static readonly DateTime Opened = new(2026, 12, 11, 9, 0, 0, DateTimeKind.Utc);

    private readonly Guid _tenant = Guid.NewGuid();

    private async Task<CashShift> AddShiftAsync(Guid tenant, params (MovementType Type, decimal Amount, int Minute)[] movements)
    {
        var shift = CashShift.Create(Guid.NewGuid(), tenant, null, Opened, 100m).Value;
        foreach (var (type, amount, minute) in movements)
        {
            var movedAt = Opened.AddMinutes(minute);
            var recorded = type == MovementType.In
                ? shift.RecordSupplement(Guid.NewGuid(), null, amount, null, movedAt)
                : shift.RecordWithdrawal(Guid.NewGuid(), null, amount, null, movedAt, cashSales: 0m);
            Assert.True(recorded.IsSuccess);
        }

        await using var context = database.Context(tenant);
        context.CashShifts.Add(shift);
        await context.SaveChangesAsync();
        return shift;
    }

    private async Task<IReadOnlyList<CashMovement>?> FirstPageAsync(Guid tenant, Guid shiftId, int take)
    {
        await using var context = database.Context(tenant);
        return await new CashShiftRepository(context).GetMovementsPageAsync(shiftId, null, take);
    }

    [Fact]
    public async Task The_first_page_is_the_newest_movements_of_that_shift_only()
    {
        var shift = await AddShiftAsync(_tenant, (MovementType.In, 10m, 1), (MovementType.Out, 5m, 3), (MovementType.In, 7m, 2));
        await AddShiftAsync(_tenant, (MovementType.In, 99m, 9));

        var page = await FirstPageAsync(_tenant, shift.Id, take: 2);

        Assert.NotNull(page);
        Assert.Equal([5m, 7m], page.Select(m => m.Amount));
        Assert.All(page, m => Assert.Equal(shift.Id, m.CashShiftId));
    }

    [Fact]
    public async Task A_shift_without_movements_is_an_empty_page_and_a_missing_one_is_null()
    {
        var empty = await AddShiftAsync(_tenant);
        var otherStores = await AddShiftAsync(Guid.NewGuid(), (MovementType.In, 10m, 1));

        Assert.Empty((await FirstPageAsync(_tenant, empty.Id, take: 5))!);
        Assert.Null(await FirstPageAsync(_tenant, otherStores.Id, take: 5));
        Assert.Null(await FirstPageAsync(_tenant, Guid.NewGuid(), take: 5));
    }

    [Fact]
    public async Task Details_sum_supplements_and_withdrawals_without_loading_the_movements()
    {
        var shift = await AddShiftAsync(_tenant, (MovementType.In, 10m, 1), (MovementType.In, 2.5m, 2), (MovementType.Out, 4m, 3));
        var empty = await AddShiftAsync(_tenant);

        await using var context = database.Context(_tenant);
        var repository = new CashShiftRepository(context);
        var details = await repository.GetDetailsByIdAsync(shift.Id);
        var noMovements = await repository.GetDetailsByIdAsync(empty.Id);

        Assert.Equal((12.5m, 4m, 100m), (details!.TotalSupplements, details.TotalWithdrawals, details.StartingCash));
        Assert.Equal((0m, 0m), (noMovements!.TotalSupplements, noMovements.TotalWithdrawals));
        Assert.Null(await repository.GetDetailsByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task A_missing_shift_is_not_found()
    {
        var result = await Handle(Repository(_ => null), new GetCashShiftMovementsQuery(Guid.NewGuid()));

        Assert.Equal("cashshift.not_found", result.Error.Code);
    }

    [Fact]
    public async Task A_cursor_this_list_did_not_issue_is_refused_before_reading()
    {
        var read = false;
        var result = await Handle(
            Repository(_ => { read = true; return []; }),
            new GetCashShiftMovementsQuery(Guid.NewGuid(), new PageRequest("not-a-cursor")));

        Assert.Equal(PaginationErrors.InvalidCursor.Code, result.Error.Code);
        Assert.False(read);
    }

    [Fact]
    public async Task A_full_page_points_its_cursor_at_the_last_movement_returned()
    {
        var shiftId = Guid.NewGuid();
        var rows = Enumerable.Range(0, 3)
            .Select(i => Movement(shiftId, Opened.AddMinutes(-i)))
            .ToList();
        object?[]? asked = null;

        var result = await Handle(
            Repository(args => { asked = args; return rows; }),
            new GetCashShiftMovementsQuery(shiftId, new PageRequest(PageSize: 2)));

        var page = result.Value;
        Assert.Null(asked![1]);
        Assert.Equal(3, (int)asked[2]!);
        Assert.True(page.HasMore);
        Assert.Equal(rows.Take(2).Select(m => m.Id), page.Items.Select(i => i.Id));
        Assert.Equal(new CashMovementsCursor(rows[1].MovedAt, rows[1].Id),
            CursorCodec.Decode<CashMovementsCursor>(page.NextCursor).Value);
        Assert.All(page.Items, i =>
        {
            Assert.Equal("sale", i.Type);
            Assert.Equal([PaymentMethodType.Cash], i.PaymentMethods);
        });
    }

    private static CashMovement Movement(Guid shiftId, DateTime movedAt) =>
        CashMovement.Create(Guid.NewGuid(), Guid.NewGuid(), shiftId, null, MovementType.Sale, 10m, null, movedAt,
            movedAt, [PaymentMethodType.Cash]).Value;

    private static ICashShiftRepository Repository(Func<object?[], IReadOnlyList<CashMovement>?> page) =>
        Fake<ICashShiftRepository>(("GetMovementsPageAsync", args => Task.FromResult(page(args))));

    private static Task<Result<CursorPageResponse<CashMovementResponse>>> Handle(
        ICashShiftRepository repository, GetCashShiftMovementsQuery query) =>
        new GetCashShiftMovementsQueryHandler(repository).Handle(query, CancellationToken.None);
}
