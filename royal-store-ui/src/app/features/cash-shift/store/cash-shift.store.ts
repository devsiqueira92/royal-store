import {
  loadCashShifts,
  loadCashShiftDetails,
  loadCurrentCashShift,
  openCashShift,
  closeCashShift,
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
  closeCashShift,
  loadCashShiftMovements,
  recordSupplement,
  recordWithdrawal,
  refreshCurrentAfterMovement,
  notifyCashMovementRecorded,
};
