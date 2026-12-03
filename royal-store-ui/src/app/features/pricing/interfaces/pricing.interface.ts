import { ProductListItem } from '@app/features/product/interfaces/product-list-item.interface';

/** One monthly fixed cost of the store (rent, payroll, energy…). */
export interface FixedExpense {
  id: string;
  description: string;
  /** Monthly amount, already normalised when imported from a non-monthly recurrence. */
  amount: number;
  /** Set when the row came from a recurring-expense template, so a re-import replaces it. */
  recurrenceId: string | null;
}

/** Everything the divisor markup needs. Rates are percentages (`12` = 12%). */
export interface PricingInput {
  cost: number;
  taxRate: number;
  /** Average payment fee. */
  cardRate: number;
  /** The part of the average payment fee that is an amount, not a percentage. */
  cardFixed: number;
  fixedExpenseRate: number;
  commissionRate: number;
  marginRate: number;
}

export type PricingError = 'costRequired' | 'sumTooHigh';

export interface PricingResult {
  error: PricingError | null;
  /** Sum of every percentage that comes out of the sale price (`Z` × 100). */
  totalRate: number;
  /** Suggested sale price, `cost / (1 - Z)`. `0` when there is an error. */
  price: number;
  /** `price / cost` — the equivalent multiplier markup, for reference. */
  multiplier: number;
  taxAmount: number;
  cardAmount: number;
  fixedExpenseAmount: number;
  commissionAmount: number;
  profitAmount: number;
}

/** One sale at a given price, settled by one method in a given installment count. */
export interface SaleSimulation {
  /** What the customer pays: less the method's discount, plus the fees when they are passed on. */
  charged: number;
  fee: number;
  /** What reaches the store after the fee. */
  received: number;
  /** What is left after the cost and every deduction. */
  profit: number;
  margin: number;
}

/**
 * How the fixed expenses reach the price.
 * - `revenue`: spread over the monthly revenue, as a share of every sale price.
 * - `contribution`: left out of the price; the margin is a contribution margin, and the store
 *   learns the revenue it needs to cover them (break-even). For stores that don't know their
 *   revenue yet, where a low or guessed figure would inflate every price.
 */
export type ExpenseMode = 'revenue' | 'contribution';

/** Where the current price stands against the suggested one. */
export interface PriceGap {
  /** `current - suggested`: negative when the product sells below the suggestion. */
  amount: number;
  /** Size of the gap, unsigned: what the text shows next to "below"/"above". */
  distance: number;
  /** Same gap in percent of the suggested price. */
  percent: number;
  position: 'below' | 'above' | 'on';
}

/** One product priced with the store's figures and its own cost and tax. */
export interface PricingRow {
  product: ProductListItem;
  taxRate: number;
  /** The tax was typed for this product instead of coming from the store default. */
  taxOverridden: boolean;
  input: PricingInput;
  result: PricingResult;
  currentPrice: number | null;
  currentMargin: number | null;
  gap: PriceGap | null;
}

/** Store-wide figures kept between visits. */
export interface PricingSettings {
  expenses: FixedExpense[];
  monthlyRevenue: number | null;
  expenseMode: ExpenseMode;
  /** Installments its sales usually have, by payment method id: the count whose fees enter the price. */
  usualInstallments: Record<string, number>;
  commissionRate: number;
  marginRate: number;
  /** Default tax on the sale price (e.g. the Simples Nacional rate), used by every product… */
  taxRate: number;
  /** …unless the product has its own rate here, by product id. */
  taxOverrides: Record<string, number>;
}
