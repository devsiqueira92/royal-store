import { cashShiftFeature } from './cash-shift.reducer';

export const {
  selectShifts,
  selectIsLoadingShifts,
  selectShiftDetails,
  selectIsLoadingShiftDetails,
  selectCurrent,
  selectCurrentLoaded,
  selectIsOpening,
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
