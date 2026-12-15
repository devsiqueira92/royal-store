import {
  loadCashShifts,
  loadCashShiftDetails,
  loadCurrentCashShift,
  openCashShift,
  loadPendingValidation,
  closeCashShift,
  confirmCashShift,
  loadCashShiftMovements,
  recordSupplement,
  recordWithdrawal,
  refreshCurrentAfterMovement,
  notifyCashMovementRecorded,
} from './cash-shift.effects';

export const cashShiftStore = {
  loadCashShifts,
  loadCashShiftDetails,
  loadCurrentCashShift,
  openCashShift,
  loadPendingValidation,
  closeCashShift,
  confirmCashShift,
  loadCashShiftMovements,
  recordSupplement,
  recordWithdrawal,
  refreshCurrentAfterMovement,
  notifyCashMovementRecorded,
};
