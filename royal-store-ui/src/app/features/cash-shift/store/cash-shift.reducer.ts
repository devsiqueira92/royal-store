import { createFeature, createReducer, on } from '@ngrx/store';
import { CashShift } from '../interfaces/cash-shift.interface';
import { CashMovementResponse } from '../interfaces/cash-movement-response.interface';
import { CashShiftListItem } from '../interfaces/cash-shift-list-item.interface';
import { CashShiftDetails } from '../interfaces/cash-shift-details.interface';
import { PendingValidationShift } from '../interfaces/pending-validation-shift.interface';
import { CashShiftActions } from './cash-shift.actions';

export interface CashShiftState {
  shifts: CashShiftListItem[];
  isLoadingShifts: boolean;
  shiftDetails: CashShiftDetails | null;
  isLoadingShiftDetails: boolean;
  current: CashShift | null;
  currentLoaded: boolean;
  isOpening: boolean;
  /** The caller's shifts closed by the system, waiting for validation: they block opening another. */
  pendingValidation: PendingValidationShift[];
  pendingValidationLoaded: boolean;
  isClosing: boolean;
  movements: CashMovementResponse[];
  movementsShiftId: string | null;
  isLoadingMovements: boolean;
  isLoadingMoreMovements: boolean;
  /** Echoed back as `cursor` for the next page; `null` once the last page is in. */
  movementsNextCursor: string | null;
  hasMoreMovements: boolean;
  isRecordingMovement: boolean;
  lastRecordedMovement: CashMovementResponse | null;
  error: string | null;
}

export const initialCashShiftState: CashShiftState = {
  shifts: [],
  isLoadingShifts: false,
  shiftDetails: null,
  isLoadingShiftDetails: false,
  current: null,
  currentLoaded: false,
  isOpening: false,
  pendingValidation: [],
  pendingValidationLoaded: false,
  isClosing: false,
  movements: [],
  movementsShiftId: null,
  isLoadingMovements: false,
  isLoadingMoreMovements: false,
  movementsNextCursor: null,
  hasMoreMovements: false,
  isRecordingMovement: false,
  lastRecordedMovement: null,
  error: null,
};

export const cashShiftFeature = createFeature({
  name: 'cashShift',
  reducer: createReducer(
    initialCashShiftState,
    on(CashShiftActions.loadShifts, (state): CashShiftState => ({
      ...state,
      isLoadingShifts: true,
      error: null,
    })),
    on(CashShiftActions.loadShiftsSuccess, (state, { shifts }): CashShiftState => ({
      ...state,
      shifts,
      isLoadingShifts: false,
    })),
    on(CashShiftActions.loadShiftsFailure, (state, { error }): CashShiftState => ({
      ...state,
      isLoadingShifts: false,
      error,
    })),
    on(CashShiftActions.loadShiftDetails, (state, { shiftId }): CashShiftState => ({
      ...state,
      shiftDetails: state.shiftDetails?.id === shiftId ? state.shiftDetails : null,
      isLoadingShiftDetails: true,
      error: null,
    })),
    on(CashShiftActions.loadShiftDetailsSuccess, (state, { shiftDetails }): CashShiftState => ({
      ...state,
      shiftDetails,
      isLoadingShiftDetails: false,
    })),
    on(CashShiftActions.loadShiftDetailsFailure, (state, { error }): CashShiftState => ({
      ...state,
      isLoadingShiftDetails: false,
      error,
    })),
    on(CashShiftActions.clearShiftDetails, (state): CashShiftState => ({
      ...state,
      shiftDetails: null,
    })),
    on(CashShiftActions.loadCurrent, (state): CashShiftState => ({
      ...state,
      currentLoaded: false,
      error: null,
    })),
    on(CashShiftActions.loadCurrentSuccess, (state, { cashShift }): CashShiftState => ({
      ...state,
      current: cashShift,
      currentLoaded: true,
    })),
    // `currentLoaded` means "the lookup finished", not "a shift exists". The
    // shell renders nothing until it flips, so leaving it false on failure made
    // a single failed request (API down, 500, dropped connection) hide the
    // entire authenticated app with no way out. The error still surfaces
    // through the HTTP error interceptor.
    on(CashShiftActions.loadCurrentFailure, (state, { error }): CashShiftState => ({
      ...state,
      currentLoaded: true,
      error,
    })),
    on(CashShiftActions.openCashShift, (state): CashShiftState => ({
      ...state,
      isOpening: true,
      error: null,
    })),
    on(CashShiftActions.openCashShiftSuccess, (state, { cashShift }): CashShiftState => ({
      ...state,
      current: cashShift,
      isOpening: false,
    })),
    on(CashShiftActions.openCashShiftFailure, (state, { error }): CashShiftState => ({
      ...state,
      isOpening: false,
      error,
    })),
    on(CashShiftActions.loadPendingValidationSuccess, (state, { shifts }): CashShiftState => ({
      ...state,
      pendingValidation: shifts,
      pendingValidationLoaded: true,
    })),
    // Unknown is treated as none: the API refuses the opening anyway, and the refusal reloads it.
    on(CashShiftActions.loadPendingValidationFailure, (state): CashShiftState => ({
      ...state,
      pendingValidationLoaded: true,
    })),
    on(CashShiftActions.closeCashShift, CashShiftActions.confirmCashShift, (state): CashShiftState => ({
      ...state,
      isClosing: true,
      error: null,
    })),
    on(CashShiftActions.closeCashShiftSuccess, (state, { result }): CashShiftState => ({
      ...state,
      pendingValidation: state.pendingValidation.filter(shift => shift.id !== result.id),
      // Closing someone else's shift by id leaves the caller's own shift open.
      current: state.current?.id === result.id ? null : state.current,
      shiftDetails:
        state.shiftDetails?.id === result.id
          ? {
              ...state.shiftDetails,
              closedAt: result.closedAt,
              expectedEndingCash: result.expectedEndingCash,
              actualEndingCash: result.actualEndingCash,
              closingNote: result.closingNote,
              status: 'closed',
              canClose: false,
            }
          : state.shiftDetails,
      shifts: state.shifts.map(shift =>
        shift.id === result.id
          ? { ...shift, closedAt: result.closedAt, status: 'closed', canClose: false }
          : shift,
      ),
      isClosing: false,
    })),
    on(CashShiftActions.closeCashShiftFailure, (state, { error }): CashShiftState => ({
      ...state,
      isClosing: false,
      error,
    })),
    on(CashShiftActions.loadMovements, (state, { shiftId }): CashShiftState => ({
      ...state,
      movements: state.movementsShiftId === shiftId ? state.movements : [],
      isLoadingMovements: true,
      isLoadingMoreMovements: false,
      error: null,
    })),
    on(CashShiftActions.loadMoreMovements, (state): CashShiftState =>
      state.hasMoreMovements && !state.isLoadingMovements
        ? { ...state, isLoadingMoreMovements: true, error: null }
        : state,
    ),
    on(
      CashShiftActions.loadMovementsSuccess,
      (state, { shiftId, page, append }): CashShiftState => ({
        ...state,
        // A movement recorded while browsing is newer than the cursor, so it never comes back in a
        // later page; the id filter only guards against a duplicate.
        movements: append
          ? [
              ...state.movements,
              ...page.items.filter(item => !state.movements.some(m => m.id === item.id)),
            ]
          : page.items,
        movementsShiftId: shiftId,
        movementsNextCursor: page.nextCursor,
        hasMoreMovements: page.hasMore,
        isLoadingMovements: false,
        isLoadingMoreMovements: false,
      }),
    ),
    on(CashShiftActions.loadMovementsFailure, (state, { error }): CashShiftState => ({
      ...state,
      isLoadingMovements: false,
      isLoadingMoreMovements: false,
      error,
    })),
    on(
      CashShiftActions.recordSupplement,
      CashShiftActions.recordWithdrawal,
      (state): CashShiftState => ({
        ...state,
        isRecordingMovement: true,
        lastRecordedMovement: null,
        error: null,
      }),
    ),
    on(CashShiftActions.recordCashMovementSuccess, (state, { movement }): CashShiftState => ({
      ...state,
      current:
        state.current?.id === movement.cashShiftId
          ? applyMovement(state.current, movement)
          : state.current,
      // API returns movements newest first; prepend only when the loaded list is this shift's.
      movements:
        state.movementsShiftId === movement.cashShiftId
          ? [movement, ...state.movements]
          : state.movements,
      isRecordingMovement: false,
      lastRecordedMovement: movement,
    })),
    on(CashShiftActions.recordCashMovementFailure, (state, { error }): CashShiftState => ({
      ...state,
      isRecordingMovement: false,
      error,
    })),
    on(CashShiftActions.clearLastRecordedMovement, (state): CashShiftState => ({
      ...state,
      lastRecordedMovement: null,
    })),
  ),
});

// Mirrors the API's expected cash formula: startingCash + cashSales + supplements - withdrawals.
function applyMovement(cashShift: CashShift, movement: CashMovementResponse): CashShift {
  if (movement.type === 'sale') {
    return cashShift;
  }

  if (movement.type === 'supplement') {
    return {
      ...cashShift,
      totalSupplements: cashShift.totalSupplements + movement.amount,
      expectedCash: cashShift.expectedCash + movement.amount,
    };
  }

  return {
    ...cashShift,
    totalWithdrawals: cashShift.totalWithdrawals + movement.amount,
    expectedCash: cashShift.expectedCash - movement.amount,
  };
}
