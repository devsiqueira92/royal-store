import { CashShiftStatus } from './cash-shift-overview.interface';

export interface CashShiftListItem {
  id: string;
  userId: string | null;
  userName: string | null;
  startingCash: number;
  openedAt: string;
  closedAt: string | null;
  status: CashShiftStatus;
  totalSales: number;
  totalSupplements: number;
  totalWithdrawals: number;
  cashSales: number;
  creditCardSales: number;
  cardSales: number;
  salesCount: number;
  numberOfMovements: number;
  /** The shift is open (close) or waits for validation (confirm), and the caller operates it or holds cashRegister.close. */
  canClose: boolean;
}
