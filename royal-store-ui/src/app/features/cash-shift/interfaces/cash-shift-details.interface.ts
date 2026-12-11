import { CashShiftOverview } from './cash-shift-overview.interface';

export interface CashShiftDetails extends CashShiftOverview {
  userId: string | null;
  userName: string | null;
  expectedEndingCash: number | null;
  closingNote: string | null;
  /** The shift is open and the caller operates it or holds cashRegister.close. */
  canClose: boolean;
}
