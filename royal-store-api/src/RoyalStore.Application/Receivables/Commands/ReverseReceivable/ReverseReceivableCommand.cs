using MediatR;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Receivables.Commands.ReverseReceivable;

/// <summary>Undoes the baixa of an installment: it is open again, scheduled or pending as before.</summary>
public sealed record ReverseReceivableCommand(Guid Id) : IRequest<Result>;
