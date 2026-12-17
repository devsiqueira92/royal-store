using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Receivables;

public static class ReceivableErrors
{
    public static readonly Error NotFound = Error.NotFound("receivable.not_found", "Installment was not found.");

    public static readonly Error ConcurrentUpdate = Error.Conflict("receivable.concurrent_update",
        "The installment was changed by another operation. Refresh and try again.");
}
