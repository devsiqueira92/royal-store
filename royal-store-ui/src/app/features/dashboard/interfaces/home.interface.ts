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

/** Wire shape of `GET api/dashboard/at-risk-customers`: RFM "at risk" customers, the most valuable first. */
export interface AtRiskCustomers {
  totalCount: number;
  /** What every at-risk customer spent in the last 12 months. */
  totalSpentInWindow: number;
  items: AtRiskCustomer[];
}

export interface AtRiskCustomer {
  customerId: string;
  name: string;
  /** ISO date-time. */
  lastPurchaseAt: string;
  daysSinceLastPurchase: number;
  /** Purchases in the last 12 months. */
  purchasesInWindow: number;
  spentInWindow: number;
}

/** Wire shape of `GET api/dashboard/setup-checklist`: which first-setup tasks are done. */
export interface SetupChecklist {
  /** The signed-in user's CPF/CNPJ is on file. */
  hasProfileDocument: boolean;
  hasIbsCbsRule: boolean;
  /** At least one active tax profile. */
  hasTaxProfile: boolean;
  hasCategory: boolean;
  hasProduct: boolean;
  hasBillingDetails: boolean;
}

export type SetupTaskId = 'profileDocument' | 'ibsCbsRule' | 'taxProfile' | 'category' | 'product' | 'billingDetails';

export interface SetupTask {
  id: SetupTaskId;
  /** Where the task is done. */
  route: string;
  done: boolean;
}

/** Tax profile card: `missing` asks the store to register one. */
export type TaxProfileStatus = 'loading' | 'error' | 'missing' | 'ok';
