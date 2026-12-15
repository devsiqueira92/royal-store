using Microsoft.Extensions.Options;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Notifications;
using RoyalStore.Application.Options;
using RoyalStore.Application.Sales;
using RoyalStore.Application.Sales.Commands.AutoCloseCashShifts;
using RoyalStore.Application.Sales.Commands.ConfirmCashShift;
using RoyalStore.Application.Sales.Commands.OpenCashShift;
using RoyalStore.Domain.Notifications;
using RoyalStore.Domain.Permissions;
using RoyalStore.Domain.Sales;
using RoyalStore.Infrastructure.Persistence.Repositories;
using RoyalStore.Infrastructure.Tests.Persistence;
using static RoyalStore.Infrastructure.Tests.Fakes;

namespace RoyalStore.Infrastructure.Tests.Sales;

/// <summary>Shifts left open are closed at 23:59:59 of the day they were opened (store time), wait for validation,
/// and their operator is told; a count confirms them.</summary>
public sealed class CashShiftAutoCloseTests(RoyalStoreDatabase database) : IClassFixture<RoyalStoreDatabase>
{
    private static readonly TimeZoneInfo SaoPaulo = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    /// <summary>09:00 in São Paulo on 11/12.</summary>
    private static readonly DateTime Opened = new(2026, 12, 11, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>23:59:59 in São Paulo on 11/12.</summary>
    private static readonly DateTime EndOfOpeningDay = new(2026, 12, 12, 2, 59, 59, DateTimeKind.Utc);

    private readonly Guid _tenant = Guid.NewGuid();

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private CashShift NewShift(string? userId = "op", DateTime? openedAt = null) =>
        CashShift.Create(Guid.NewGuid(), _tenant, userId, openedAt ?? Opened, 100m).Value;

    [Fact]
    public void The_store_day_ends_at_its_last_second_in_the_store_zone()
    {
        Assert.Equal(new DateOnly(2026, 12, 11), StoreDay.Of(Opened, SaoPaulo));
        Assert.Equal(EndOfOpeningDay, StoreDay.EndUtc(new DateOnly(2026, 12, 11), SaoPaulo));
        Assert.Equal(new DateTime(2026, 12, 12, 3, 0, 0, DateTimeKind.Utc), StoreDay.StartUtc(new DateOnly(2026, 12, 12), SaoPaulo));
    }

    [Fact]
    public void A_shift_closed_by_the_system_waits_for_validation_and_takes_nothing_more()
    {
        var shift = NewShift();

        Assert.True(shift.AutoClose(EndOfOpeningDay, cashSales: 50m).IsSuccess);

        Assert.Equal((CashShiftStatus.PendingValidation, EndOfOpeningDay, 150m, (decimal?)null),
            (shift.Status, shift.ClosedAt, shift.ExpectedEndingCash, shift.ActualEndingCash));
        Assert.True(shift.RecordSupplement(Guid.NewGuid(), "op", 10m, null, DateTime.UtcNow).IsFailure);
        Assert.Equal("cashshift.already_closed", shift.Close(150m, 50m).Error.Code);
    }

    [Fact]
    public void Confirming_records_the_count_and_closes_it_only_once_it_waits_for_validation()
    {
        var shift = NewShift();
        Assert.Equal("cashshift.not_pending_validation", shift.ConfirmValidation(100m, null, DateTime.UtcNow).Error.Code);

        shift.AutoClose(EndOfOpeningDay, cashSales: 50m);
        var validatedAt = new DateTime(2026, 12, 12, 13, 0, 0, DateTimeKind.Utc);

        Assert.True(shift.ConfirmValidation(140m, "  faltou troco  ", validatedAt).IsSuccess);

        Assert.Equal((CashShiftStatus.Closed, EndOfOpeningDay, 150m, (decimal?)140m, "faltou troco", (DateTime?)validatedAt),
            (shift.Status, shift.ClosedAt, shift.ExpectedEndingCash, shift.ActualEndingCash, shift.ClosingNote, shift.ValidatedAt));
        Assert.True(shift.ConfirmValidation(140m, null, validatedAt).IsFailure);
    }

    [Fact]
    public void A_shift_closed_by_hand_is_closed_at_once()
    {
        var shift = NewShift();

        Assert.True(shift.Close(100m, 0m).IsSuccess);

        Assert.Equal((CashShiftStatus.Closed, (DateTime?)null), (shift.Status, shift.ValidatedAt));
    }

    [Fact]
    public async Task The_run_closes_the_shifts_of_past_days_and_tells_each_operator()
    {
        var shift = NewShift();
        DateTime? cutoff = null;
        Notification? stored = null;
        var saves = 0;

        var unitOfWork = Fake<IUnitOfWork>(("SaveChangesAsync", _ => { saves++; return Task.FromResult(1); }));
        var publisher = new NotificationPublisher(
            Fake<INotificationRepository>(("AddAsync", a => { stored = (Notification)a[0]!; return Task.CompletedTask; })),
            unitOfWork,
            Fake<IUniqueConstraintDetector>(),
            TimeProvider.System);

        var handler = new AutoCloseCashShiftsCommandHandler(
            Fake<ICashShiftRepository>(
                ("GetOpenOpenedBeforeAsync", a =>
                {
                    cutoff = (DateTime)a[0]!;
                    return Task.FromResult<IReadOnlyList<CashShift>>([shift]);
                }),
                ("GetPendingValidationAsync", _ => Task.FromResult<IReadOnlyList<PendingValidationShift>>(
                    [new PendingValidationShift(shift.Id, "op", "Ana", shift.OpenedAt)]))),
            Fake<ISaleRepository>(("GetShiftSalesTotalsAsync", _ =>
                Task.FromResult(new ShiftSalesTotals(80m, 50m, 30m, 0m, 2)))),
            unitOfWork,
            publisher,
            Fake<ITenantContext>(("get_TenantId", _ => _tenant)),
            Options.Create(new CashShiftAutoCloseOptions()),
            // 00:10 in São Paulo on 12/12.
            new FixedTime(new DateTimeOffset(2026, 12, 12, 3, 10, 0, TimeSpan.Zero)));

        var result = await handler.Handle(new AutoCloseCashShiftsCommand(), CancellationToken.None);

        Assert.Equal(1, result.Value);
        Assert.Equal(new DateTime(2026, 12, 12, 3, 0, 0, DateTimeKind.Utc), cutoff);
        Assert.Equal((CashShiftStatus.PendingValidation, EndOfOpeningDay, 150m),
            (shift.Status, shift.ClosedAt, shift.ExpectedEndingCash));
        Assert.Equal(2, saves);

        Assert.NotNull(stored);
        Assert.Equal((NotificationType.CashShiftPendingValidation, NotificationSourceType.CashShift, shift.Id, new DateOnly(2026, 12, 11)),
            (stored.Type, stored.SourceType, stored.SourceId, stored.OccurredOn));
        Assert.Equal(["op"], stored.Deliveries.Select(d => d.UserId));
        Assert.Contains("\"operatorName\":\"Ana\"", stored.Data);
    }

    [Fact]
    public async Task Someone_else_than_the_operator_confirms_only_with_the_close_permission()
    {
        var shift = NewShift();
        shift.AutoClose(EndOfOpeningDay, 0m);

        ConfirmCashShiftCommandHandler Handler(bool canClose) => new(
            Fake<ICashShiftRepository>(("GetByIdForUpdateAsync", _ => Task.FromResult<CashShift?>(shift))),
            Fake<IUnitOfWork>(),
            Fake<ICurrentUserService>(
                ("get_CurrentUserId", _ => "someone-else"),
                ("HasPermission", a => (Permission)a[0]! == Permission.CashRegisterClose && canClose)),
            TimeProvider.System);

        var command = new ConfirmCashShiftCommand(100m, null, shift.Id);

        Assert.Equal(CashShiftErrors.ConfirmForbidden, (await Handler(canClose: false).Handle(command, CancellationToken.None)).Error);
        Assert.Equal(CashShiftStatus.PendingValidation, shift.Status);

        var confirmed = await Handler(canClose: true).Handle(command, CancellationToken.None);

        Assert.True(confirmed.IsSuccess);
        Assert.Equal((100m, 100m), (confirmed.Value.ExpectedEndingCash, confirmed.Value.ActualEndingCash));
        Assert.Equal(CashShiftStatus.Closed, shift.Status);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_shift_waiting_for_validation_blocks_opening_another(bool pending)
    {
        var added = false;
        var handler = new OpenCashShiftCommandHandler(
            Fake<ICashShiftRepository>(
                ("GetPendingValidationByUserIdAsync", _ => Task.FromResult<IReadOnlyList<PendingValidationShift>>(
                    pending ? [new PendingValidationShift(Guid.NewGuid(), "op", null, Opened)] : [])),
                ("AddAsync", _ => { added = true; return Task.CompletedTask; })),
            Fake<IUnitOfWork>(),
            Fake<ITenantContext>(("get_TenantId", _ => _tenant)),
            Fake<ICurrentUserService>(("get_CurrentUserId", _ => "op")));

        var result = await handler.Handle(new OpenCashShiftCommand(100m), CancellationToken.None);

        Assert.Equal(!pending, result.IsSuccess);
        Assert.Equal(!pending, added);
        if (pending)
            Assert.Equal(CashShiftErrors.PendingValidation, result.Error);
    }

    [Fact]
    public async Task The_store_reads_its_open_shifts_of_past_days_and_those_waiting_for_validation()
    {
        // No operator: the user table is not what is under test.
        var pastOpen = NewShift(userId: null);
        var todayOpen = NewShift(userId: null, openedAt: Opened.AddDays(1));
        var pending = NewShift(userId: null, openedAt: Opened.AddHours(-1));
        pending.AutoClose(EndOfOpeningDay, 0m);
        var closed = NewShift(userId: null);
        closed.Close(100m, 0m);

        await using (var context = database.Context(_tenant))
        {
            context.CashShifts.AddRange(pastOpen, todayOpen, pending, closed);
            await context.SaveChangesAsync();
        }

        await using (var context = database.Context(_tenant))
        {
            var repository = new CashShiftRepository(context);

            var open = await repository.GetOpenOpenedBeforeAsync(Opened.AddHours(12));
            Assert.Equal([pastOpen.Id], open.Select(s => s.Id));

            var waiting = await repository.GetPendingValidationAsync();
            Assert.Equal([pending.Id], waiting.Select(s => s.Id));
        }

        await using (var other = database.Context(Guid.NewGuid()))
            Assert.Empty(await new CashShiftRepository(other).GetPendingValidationAsync());
    }
}
