import { CashShiftOverview, CashShiftStatus } from './cash-shift-overview.interface';

export interface CashShiftDetails extends CashShiftOverview {
  userId: string | null;
  userName: string | null;
  status: CashShiftStatus;
  /** When a shift closed by the system was confirmed; null for one closed by hand. */
  validatedAt: string | null;
  expectedEndingCash: number | null;
  closingNote: string | null;
  /** The shift is open (close) or waits for validation (confirm), and the caller operates it or holds cashRegister.close. */
  canClose: boolean;
}
