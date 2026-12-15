import { PaymentMethodType } from '@app/shared/enum/payment-method-type.enum';

/** Where the customer stands by recency, frequency and monetary value (camelCase `RfmSegment` from the API). */
export type RfmSegment =
  | 'noPurchases'
  | 'champion'
  | 'loyal'
  | 'new'
  | 'atRisk'
  | 'lost'
  | 'regular';

/**
 * Totals cover every sale; the `Last12Months` values and the frequency/monetary
 * scores cover the last 365 days. Scores go 1 to 5 (0 without purchases).
 */
export interface CustomerRfm {
  firstPurchaseAt: string | null;
  lastPurchaseAt: string | null;
  daysSinceLastPurchase: number | null;
  purchaseCount: number;
  totalSpent: number;
  averageTicket: number;
  purchasesLast12Months: number;
  spentLast12Months: number;
  recencyScore: number;
  frequencyScore: number;
  monetaryScore: number;
  segment: RfmSegment;
}

export interface CustomerPurchaseItem {
  productName: string;
  quantity: number;
  totalPrice: number;
}

/** `name` is the catalog entry; both null only if it can't be resolved. */
export interface CustomerPurchasePayment {
  name: string | null;
  paymentMethod: PaymentMethodType | null;
  amount: number;
}

export interface CustomerPurchase {
  saleId: string;
  soldAt: string;
  totalAmount: number;
  items: CustomerPurchaseItem[];
  payments: CustomerPurchasePayment[];
}

export interface CustomerPurchaseHistory {
  rfm: CustomerRfm;
  /** Newest first. */
  recentPurchases: CustomerPurchase[];
}

/** One RFM dimension as the summary draws it. */
export interface RfmScoreView {
  key: 'recency' | 'frequency' | 'monetary';
  score: number;
}

/** A purchase as the list shows it: products folded into one line. */
export interface CustomerPurchaseRow {
  saleId: string;
  soldAt: string;
  totalAmount: number;
  /** First products of the sale, e.g. "2× Camiseta, 1× Calça". */
  productsSummary: string;
  /** Products beyond the summary. */
  moreProducts: number;
  payments: CustomerPurchasePayment[];
}
