using MediatR;
using RoyalStore.Application.Payments.Common;
using RoyalStore.Application.Payments.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Payments.Commands.CreatePayment;

public record CreatePaymentCommand(
    string Name,
    string PaymentType,
    int MaxInstallments,
    IReadOnlyList<string>? AcceptedBrands = null,
    IReadOnlyList<PaymentFeeDto>? Fees = null,
    int? Discount = null,
    bool? PassFeesToCustomer = null,
    int? SettlementDays = null,
    int? SettlementIntervalDays = null) : IRequest<Result<PaymentResponse>>, IPaymentRequest;
