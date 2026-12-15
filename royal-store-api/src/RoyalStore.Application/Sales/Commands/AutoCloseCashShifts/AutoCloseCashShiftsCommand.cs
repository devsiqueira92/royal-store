using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Notifications;
using RoyalStore.Application.Options;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Notifications;

namespace RoyalStore.Application.Sales.Commands.AutoCloseCashShifts;

/// <summary>
/// Closes the current store's shifts still open from a day that has ended, at 23:59:59 of the day each was opened,
/// and tells their operators they wait for validation. Run by the auto-close worker inside the store's tenant scope.
/// </summary>
/// <returns>How many shifts were closed now.</returns>
public sealed record AutoCloseCashShiftsCommand : IRequest<Result<int>>;

public sealed class AutoCloseCashShiftsCommandHandler(
    ICashShiftRepository cashShiftRepository,
    ISaleRepository saleRepository,
    IUnitOfWork unitOfWork,
    NotificationPublisher publisher,
    ITenantContext tenantContext,
    IOptions<CashShiftAutoCloseOptions> options,
    TimeProvider timeProvider)
    : IRequestHandler<AutoCloseCashShiftsCommand, Result<int>>
{
    public async Task<Result<int>> Handle(AutoCloseCashShiftsCommand request, CancellationToken cancellationToken)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone);
        var today = StoreDay.Of(timeProvider.GetUtcNow().UtcDateTime, zone);

        var shifts = await cashShiftRepository.GetOpenOpenedBeforeAsync(StoreDay.StartUtc(today, zone), cancellationToken);
        foreach (var shift in shifts)
        {
            var totals = await saleRepository.GetShiftSalesTotalsAsync(shift.Id, cancellationToken);
            var closed = shift.AutoClose(StoreDay.EndUtc(StoreDay.Of(shift.OpenedAt, zone), zone), totals.CashSales);
            if (closed.IsFailure)
                return closed.Error;
        }

        if (shifts.Count > 0)
        {
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                // A sale or movement reached one of them after it was loaded: nothing saved, the next run tries again.
                return CashShiftErrors.ConcurrentUpdate;
            }
        }

        // Every shift still waiting, not only those closed now: a run that closed one and failed to tell its
        // operator is made good here. Publishing the same one again changes nothing.
        foreach (var pending in await cashShiftRepository.GetPendingValidationAsync(cancellationToken))
        {
            var notification = Notification.CashShiftPendingValidation(
                tenantContext.TenantId, pending.Id, StoreDay.Of(pending.OpenedAt, zone), pending.OperatorName);
            if (notification.IsFailure)
                return notification.Error;

            IReadOnlyCollection<string>? operatorOnly = pending.UserId is { } userId ? [userId] : null;
            await publisher.PublishAsync(notification.Value, operatorOnly, cancellationToken);
        }

        return shifts.Count;
    }
}
