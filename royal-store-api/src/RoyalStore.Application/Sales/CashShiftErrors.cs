using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Sales;

/// <summary>Application-level cash shift refusals. The aggregate's own invariants stay in <c>CashShift</c>.</summary>
public static class CashShiftErrors
{
    /// <summary>No shift with this id in the caller's store; another store's shift is reported the same way.</summary>
    public static readonly Error NotFound =
        Error.NotFound("cashshift.not_found", "Cash shift not found.");

    public static readonly Error NoOpenShift =
        Error.NotFound("cashshift.no_open_shift", "No active cash shift found for this user.");

    public static readonly Error AlreadyOpen =
        Error.Conflict("cashshift.already_open", "A cash shift is already open for this user.");

    public static readonly Error CloseForbidden =
        Error.Forbidden("cashshift.close_forbidden",
            "Only the shift's operator or a user allowed to close registers can close this shift.");

    /// <summary>The caller has a shift closed by the system still waiting for validation.</summary>
    public static readonly Error PendingValidation =
        Error.Conflict("cashshift.pending_validation",
            "A cash shift closed at the end of its day waits for validation. Confirm it before opening another.");

    public static readonly Error ConfirmForbidden =
        Error.Forbidden("cashshift.confirm_forbidden",
            "Only the shift's operator or a user allowed to close registers can confirm this shift.");

    /// <summary>The shift changed (movement, sale or close) after it was loaded; nothing was saved.</summary>
    public static readonly Error ConcurrentUpdate =
        Error.Conflict("cashshift.concurrent_update",
            "The cash shift was changed by another operation. Refresh and try again.");
}
