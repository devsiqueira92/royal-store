import { PaymentMethodType } from '@app/shared/enum/payment-method-type.enum';

/** `scheduled`: guaranteed by the acquirer or bank. `pending`: the customer still pays it. */
export type ReceivableStatus = 'scheduled' | 'pending' | 'received';

/** Which installments the list shows; `open` is everything not received yet. */
export type ReceivableFilter = 'open' | 'overdue' | 'pending' | 'scheduled' | 'received' | 'all';

/** One installment of a sale received after the day of the sale (D+N). */
export interface Receivable {
  id: string;
  saleId: string;
  soldAt: string;
  /** Null on a sale without a customer. */
  customerName: string | null;
  /** The store's own name for the method. */
  paymentName: string;
  paymentMethod: PaymentMethodType;
  installment: number;
  installmentCount: number;
  /** `yyyy-MM-dd`. */
  dueDate: string;
  amount: number;
  feeAmount: number;
  netAmount: number;
  status: ReceivableStatus;
  /** Pending past its due date. */
  isOverdue: boolean;
  daysOverdue: number;
  /** Fine and interest owed on top of `amount` when overdue, as the method is configured now. */
  lateCharge: number;
  receivedOn: string | null;
  receivedAmount: number | null;
  financialAccountName: string | null;
  notes: string | null;
}

/** Pending and overdue are what customers owe; scheduled is what the acquirers deposit, net of fees. */
export interface ReceivableSummary {
  overdueAmount: number;
  overdueCount: number;
  pendingAmount: number;
  pendingCount: number;
  scheduledAmount: number;
  scheduledCount: number;
  receivedThisMonthAmount: number;
  receivedThisMonthCount: number;
}

export interface ReceivablePage {
  items: Receivable[];
  totalCount: number;
  page: number;
  pageSize: number;
  summary: ReceivableSummary;
}

export interface ReceivableQuery {
  filter: ReceivableFilter;
  /** Part of the customer's or the method's name. */
  search: string | null;
  /** 1-based. */
  page: number;
  pageSize: number;
}

/** The baixa: what reached which account, and when. */
export interface ReceiveReceivableRequest {
  /** `yyyy-MM-dd`, not after today. */
  receivedOn: string;
  amount: number;
  financialAccountId: string;
  notes: string | null;
}

export interface ReceivableFilterChip {
  value: ReceivableFilter;
  labelKey: string;
  /** Null where the summary does not count it. */
  count: number | null;
}
