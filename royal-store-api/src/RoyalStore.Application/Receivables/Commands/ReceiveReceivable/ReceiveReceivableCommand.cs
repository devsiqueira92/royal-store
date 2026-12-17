using MediatR;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Receivables.Commands.ReceiveReceivable;

/// <summary>
/// Records that an installment came in (baixa). <paramref name="Amount"/> is what reached
/// <paramref name="FinancialAccountId"/>: the installment plus the late charges, or less when the store
/// waives part of it.
/// </summary>
public sealed record ReceiveReceivableCommand(
    Guid Id,
    DateOnly ReceivedOn,
    decimal Amount,
    Guid FinancialAccountId,
    string? Notes = null) : IRequest<Result>;
