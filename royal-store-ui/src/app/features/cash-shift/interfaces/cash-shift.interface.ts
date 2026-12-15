import { CashShiftOverview } from './cash-shift-overview.interface';

/** The caller's current shift: always open, so it carries no status. */
export interface CashShift extends CashShiftOverview {
  over: number | null;
}
