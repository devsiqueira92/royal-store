using MediatR;
using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Security;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Payments.Common;
using RoyalStore.Application.Payments.DTOs;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Payments;

namespace RoyalStore.Application.Payments.Commands.CreatePayment;

public sealed class CreatePaymentCommandHandler(
    IPaymentRepository paymentRepository,
    IUnitOfWork unitOfWork,
    IUniqueConstraintDetector uniqueConstraintDetector,
    ISecurityAuditService auditService,
    ITenantContext tenantContext,
    ICurrentUserService currentUserService)
    : IRequestHandler<CreatePaymentCommand, Result<PaymentResponse>>
{
    public async Task<Result<PaymentResponse>> Handle(
        CreatePaymentCommand command,
        CancellationToken cancellationToken)
    {
        var values = PaymentValues.From(command);
        if (values.IsFailure)
            return values.Error;

        var created = Payment.Create(
            tenantContext.TenantId,
            command.Name,
            values.Value.PaymentMethod,
            command.MaxInstallments,
            values.Value.AcceptedBrands,
            values.Value.Fees,
            command.Discount ?? 0,
            command.PassFeesToCustomer ?? false,
            values.Value.Settlement);
        if (created.IsFailure)
            return created.Error;

        var payment = created.Value;

        if (await paymentRepository.ExistsByNormalizedNameAsync(payment.NormalizedName, null, cancellationToken))
            return PaymentErrors.NameTaken;

        await paymentRepository.AddRangeAsync([payment], cancellationToken);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (uniqueConstraintDetector.IsUniqueViolation(ex, PaymentErrors.NameIndex))
        {
            // A concurrent save took the name between the check and this save.
            return PaymentErrors.NameTaken;
        }

        await auditService.RecordAsync(
            "payment.created",
            tenantContext.TenantId,
            $"Payment method '{payment.Id}' created with type {payment.PaymentType} and {payment.Fees.Count} fees.",
            currentUserService.CurrentUserId ?? "unknown",
            cancellationToken);

        return PaymentResponse.From(payment);
    }
}
