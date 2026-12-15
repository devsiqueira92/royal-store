import { cashShiftFeature } from './cash-shift.reducer';

export const {
  selectShifts,
  selectIsLoadingShifts,
  selectShiftDetails,
  selectIsLoadingShiftDetails,
  selectCurrent,
  selectCurrentLoaded,
  selectIsOpening,
  selectPendingValidation,
  selectPendingValidationLoaded,
  selectIsClosing,
  selectMovements,
  selectMovementsShiftId,
  selectIsLoadingMovements,
  selectIsLoadingMoreMovements,
  selectMovementsNextCursor,
  selectHasMoreMovements,
  selectIsRecordingMovement,
  selectLastRecordedMovement,
  selectError,
} = cashShiftFeature;
