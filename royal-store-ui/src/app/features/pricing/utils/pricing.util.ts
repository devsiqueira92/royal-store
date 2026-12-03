import { IbptTax } from '@app/core/ibpt-tax/interfaces/ibpt-tax.interface';
import {
  ExpenseRecurrence,
  RecurrenceFrequency,
} from '@app/features/expense/interfaces/expense.interface';
import {
  FixedExpense,
  PriceGap,
  PricingInput,
  PricingResult,
} from '../interfaces/pricing.interface';

const roundMoney = (value: number): number => Math.round(value * 100) / 100;

const EMPTY_RESULT: Omit<PricingResult, 'error' | 'totalRate'> = {
  price: 0,
  multiplier: 0,
  taxAmount: 0,
  cardAmount: 0,
  fixedExpenseAmount: 0,
  commissionAmount: 0,
  profitAmount: 0,
};

/**
 * Divisor markup: `PV = cost / (1 - Z)`.
 *
 * Tax, card fee, commission, the fixed-expense share and the margin are all
 * percentages of the SALE price, so they cannot be added on top of the cost —
 * that is the multiplier markup, and it always undershoots the margin. A fixed payment fee
 * does not grow with the price, so it goes with the cost.
 */
export const calculatePrice = (input: PricingInput): PricingResult => {
  const totalRate =
    input.taxRate +
    input.cardRate +
    input.fixedExpenseRate +
    input.commissionRate +
    input.marginRate;

  // Z >= 1 has no price that satisfies it: the divisor is zero or negative.
  if (totalRate >= 100) {
    return { ...EMPTY_RESULT, error: 'sumTooHigh', totalRate };
  }

  if (!(input.cost > 0)) {
    return { ...EMPTY_RESULT, error: 'costRequired', totalRate };
  }

  const price = roundMoney((input.cost + input.cardFixed) / (1 - totalRate / 100));
  const share = (rate: number): number => roundMoney((price * rate) / 100);

  return {
    error: null,
    totalRate,
    price,
    multiplier: price / input.cost,
    taxAmount: share(input.taxRate),
    cardAmount: roundMoney((price * input.cardRate) / 100 + input.cardFixed),
    fixedExpenseAmount: share(input.fixedExpenseRate),
    commissionAmount: share(input.commissionRate),
    profitAmount: share(input.marginRate),
  };
};

/**
 * Net margin (percent of the price) a product really yields at `price`, with the same deductions
 * the suggestion uses. Null when there is no price or no cost to compare.
 */
export const marginAtPrice = (price: number | null, input: PricingInput): number | null => {
  if (!price || price <= 0 || !(input.cost > 0)) {
    return null;
  }

  const deductions = input.taxRate + input.cardRate + input.fixedExpenseRate + input.commissionRate;
  return ((price * (1 - deductions / 100) - input.cardFixed - input.cost) / price) * 100;
};

/** Gaps under half a cent are rounding, not a different price. */
const GAP_TOLERANCE = 0.005;

/** Where the current price stands against the suggestion. Null when either is missing. */
export const priceGap = (current: number | null, suggested: number): PriceGap | null => {
  if (!current || current <= 0 || !(suggested > 0)) {
    return null;
  }

  const amount = roundMoney(current - suggested);
  return {
    amount,
    distance: Math.abs(amount),
    percent: (amount / suggested) * 100,
    position: Math.abs(amount) < GAP_TOLERANCE ? 'on' : amount < 0 ? 'below' : 'above',
  };
};

/**
 * Monthly revenue at which the contribution margin pays the fixed expenses: past it, what each
 * sale contributes is profit. Null without expenses or without a margin to pay them.
 */
export const breakEvenRevenue = (monthlyExpenses: number, contributionRate: number): number | null =>
  monthlyExpenses > 0 && contributionRate > 0
    ? roundMoney(monthlyExpenses / (contributionRate / 100))
    : null;

/** What the fixed expenses weigh on revenue, in percent. `0` while revenue is unknown. */
export const fixedExpenseRate = (monthlyExpenses: number, monthlyRevenue: number | null): number =>
  monthlyRevenue && monthlyRevenue > 0 ? (monthlyExpenses / monthlyRevenue) * 100 : 0;

const MONTHLY_FACTOR: Record<RecurrenceFrequency, number> = {
  weekly: 52 / 12,
  monthly: 1,
  quarterly: 1 / 3,
  semiannually: 1 / 6,
  yearly: 1 / 12,
};

/** A recurring template as one monthly fixed expense, whatever its frequency. */
export const recurrenceToFixedExpense = (recurrence: ExpenseRecurrence): FixedExpense => ({
  id: recurrence.id,
  description: recurrence.description,
  amount: roundMoney(recurrence.amount * MONTHLY_FACTOR[recurrence.frequency]),
  recurrenceId: recurrence.id,
});

/** Same rule as the API's `SaleItemEnricher`: these origins use the national federal rate. */
const NATIONAL_ORIGINS = new Set(['0', '3', '4', '5']);

/** Approximate tax burden (IBPT) of an item: federal + state + municipal, in percent. */
export const approximateTaxRate = (tax: IbptTax, origin: string | null | undefined): number => {
  const federal = NATIONAL_ORIGINS.has(origin ?? '0') ? tax.nationalRate : tax.importedFederalRate;

  return Math.round((federal + tax.stateRate + tax.municipalRate) * 100) / 100;
};
