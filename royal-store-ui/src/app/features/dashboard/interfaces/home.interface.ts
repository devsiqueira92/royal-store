import { ExpenseListItem } from '@app/features/expense/interfaces/expense.interface';

/** Wire shape of `GET api/expenses/upcoming`: payables overdue or due within `days`. Amounts are what is still owed. */
export interface UpcomingExpenses {
  days: number;
  overdueCount: number;
  overdueAmount: number;
  dueSoonCount: number;
  dueSoonAmount: number;
  /** The most urgent ones only; counts and totals cover every bill. */
  items: ExpenseListItem[];
}

/** Wire shape of `GET api/dashboard/stagnant-products`: stock on hand and no sale in the last `days`. */
export interface StagnantProducts {
  days: number;
  totalCount: number;
  /** Stock at cost, every stagnant product. */
  totalStockValue: number;
  /** The ones tying up the most money. */
  items: StagnantProduct[];
}

export interface StagnantProduct {
  productId: string;
  productName: string;
  stockQuantity: number;
  stockValue: number;
  /** ISO date-time; null = never sold. */
  lastSoldAt: string | null;
  daysWithoutSale: number;
}

/** Tax profile card: `missing` asks the store to register one. */
export type TaxProfileStatus = 'loading' | 'error' | 'missing' | 'ok';
