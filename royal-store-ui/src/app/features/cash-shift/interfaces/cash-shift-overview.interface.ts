/**
 * `open` → `closed` by its operator; or `open` → `pendingValidation` when its day ended with it still open (closed
 * by the system at 23:59:59) → `closed` once someone counts the drawer and confirms.
 */
export type CashShiftStatus = 'open' | 'pendingValidation' | 'closed';

// Fields shared by the current shift and a shift loaded by id.
export interface CashShiftOverview {
  id: string;
  openedAt: string;
  closedAt: string | null;
  /** Missing on the current shift, which is always open. */
  status?: CashShiftStatus;
  startingCash: number;
  totalSales: number;
  totalSupplements: number;
  totalWithdrawals: number;
  expectedCash: number;
  cashSales: number;
  creditCardSales: number;
  debitCardSales: number;
  cardSales: number;
  salesCount: number;
  actualEndingCash: number | null;
  /** Note left when the shift was closed; only shifts loaded by id carry it. */
  closingNote?: string | null;
}
