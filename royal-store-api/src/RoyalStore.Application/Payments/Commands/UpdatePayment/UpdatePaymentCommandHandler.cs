using MediatR;
using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Security;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Payments.Common;
using RoyalStore.Application.Payments.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Payments.Commands.UpdatePayment;

public sealed class UpdatePaymentCommandHandler(
    IPaymentRepository paymentRepository,
    IUnitOfWork unitOfWork,
    IUniqueConstraintDetector uniqueConstraintDetector,
    ISecurityAuditService auditService,
    ITenantContext tenantContext,
    ICurrentUserService currentUserService)
    : IRequestHandler<UpdatePaymentCommand, Result<PaymentResponse>>
{
    public async Task<Result<PaymentResponse>> Handle(
        UpdatePaymentCommand command,
        CancellationToken cancellationToken)
    {
        var payment = await paymentRepository.GetByIdAsync(command.Id, cancellationToken);
        if (payment is null)
            return PaymentErrors.NotFound;

        var values = PaymentValues.From(command);
        if (values.IsFailure)
            return values.Error;

        // Cash shift totals and the dashboard classify past sales by the method's current type, so
        // changing it would rewrite closed shifts.
        if (values.Value.PaymentMethod != payment.PaymentMethod
            && await paymentRepository.HasSalesAsync(payment.Id, cancellationToken))
            return PaymentErrors.TypeInUse;

        var update = payment.Update(
            command.Name,
            values.Value.PaymentMethod,
            command.MaxInstallments,
            values.Value.AcceptedBrands,
            values.Value.Fees,
            command.Discount ?? payment.Discount,
            command.PassFeesToCustomer ?? payment.PassFeesToCustomer,
            values.Value.Settlement);
        if (update.IsFailure)
            return update.Error;

        if (await paymentRepository.ExistsByNormalizedNameAsync(payment.NormalizedName, payment.Id, cancellationToken))
            return PaymentErrors.NameTaken;

        try
        {
            // The method is tracked: no repository Update, which would mark the new fees as existing rows.
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (uniqueConstraintDetector.IsUniqueViolation(ex, PaymentErrors.NameIndex))
        {
            // A concurrent save took the name between the check and this save.
            return PaymentErrors.NameTaken;
        }

        await auditService.RecordAsync(
            "payment.updated",
            tenantContext.TenantId,
            $"Payment method '{payment.Id}' updated: type {payment.PaymentType}, {payment.MaxInstallments}x, {payment.Fees.Count} fees.",
            currentUserService.CurrentUserId ?? "unknown",
            cancellationToken);

        return PaymentResponse.From(payment);
    }
}
