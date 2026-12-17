import { PaymentMethodType } from '@app/shared/enum/payment-method-type.enum';
import { CardBrand, PaymentFee, SettlementTerms } from '../interfaces/payment-method.interface';

/** Fees of a payment, added up: a share of the amount (0.05 = 5%) plus a fixed amount. */
export interface FeeTerms {
  rate: number;
  fixed: number;
}

export const NO_FEES: FeeTerms = { rate: 0, fixed: 0 };

const DAYS_PER_MONTH = 30;

/** Same rule as the API (`Payment.KindOf`): fees of a kind replace each other, different kinds add up. */
const kindOf = (fee: PaymentFee): string =>
  JSON.stringify([fee.type, fee.valueType, fee.type === 'other' ? (fee.description?.toUpperCase() ?? null) : null]);

/** One for the brand beats one for any brand; then one for the count beats one for any count. */
const specificity = (fee: PaymentFee): number => (fee.brand ? 2 : 0) + (fee.installments ? 1 : 0);

/** Everything on the day of the sale. */
export const IMMEDIATE_SETTLEMENT: SettlementTerms = { settlementDays: 0, settlementIntervalDays: 0 };

export const MAX_SETTLEMENT_DAYS = 365;

/** What a new method of this type starts with, as on the API (`SettlementTerms.DefaultFor`). */
export function defaultSettlementFor(type: PaymentMethodType | null): SettlementTerms {
  switch (type) {
    case PaymentMethodType.CreditCard:
    case PaymentMethodType.StoreCard:
    case PaymentMethodType.BankSlip:
      return { settlementDays: 30, settlementIntervalDays: 30 };
    case PaymentMethodType.DebitCard:
      return { settlementDays: 1, settlementIntervalDays: 0 };
    default:
      return IMMEDIATE_SETTLEMENT;
  }
}

/**
 * Whether the acquirer or bank guarantees the money (card, Pix); a bank slip, the store's own credit or an
 * unknown method depend on the customer, so what they defer stays pending. Same rule as the API.
 */
export const guaranteesSettlement = (type: PaymentMethodType | null): boolean =>
  type !== PaymentMethodType.BankSlip && type !== PaymentMethodType.StoreCard && type !== PaymentMethodType.Other;

/**
 * Months the money is brought forward on average, as on the API (`SettlementTerms.AnticipatedMonthsFor`):
 * the k-th installment would fall due k months after the sale, and is received D+N instead.
 */
export function anticipatedMonthsFor(terms: SettlementTerms, installments: number): number {
  const count = Math.max(installments, 1);
  let anticipated = 0;
  for (let k = 0; k < count; k++) {
    anticipated += Math.max(0, (k + 1) * DAYS_PER_MONTH - (terms.settlementDays + k * terms.settlementIntervalDays));
  }
  return anticipated / (count * DAYS_PER_MONTH);
}

const periodsOf = (fee: PaymentFee, months: number): number =>
  fee.period === 'monthly' ? months : fee.period === 'daily' ? months * DAYS_PER_MONTH : 1;

/**
 * What a payment costs in these terms. Mirrors `Payment.FeesFor` on the API, which recomputes it when the
 * sale is registered and refuses a total that does not match. Late charges are not a cost of the sale.
 */
export function feeTermsFor(
  fees: readonly PaymentFee[],
  brand: CardBrand | null,
  installments: number,
  settlement: SettlementTerms = IMMEDIATE_SETTLEMENT,
): FeeTerms {
  const months = anticipatedMonthsFor(settlement, installments);
  const chosen = new Map<string, PaymentFee>();
  for (const fee of fees) {
    const applies =
      fee.type !== 'lateFine' &&
      fee.type !== 'lateInterest' &&
      (fee.brand === null || fee.brand === brand) &&
      (fee.installments === null || fee.installments === installments);
    const current = chosen.get(kindOf(fee));
    if (applies && (!current || specificity(fee) > specificity(current))) {
      chosen.set(kindOf(fee), fee);
    }
  }

  return [...chosen.values()].reduce<FeeTerms>((terms, fee) => {
    const value = fee.value * periodsOf(fee, months);
    return fee.valueType === 'percentage'
      ? { ...terms, rate: terms.rate + value / 100 }
      : { ...terms, fixed: terms.fixed + value };
  }, NO_FEES);
}

/**
 * What to charge for `due` to be left once the fees are taken. Adding the percentage alone would fall
 * short: the fees are also taken from what was added.
 */
export function chargeFor(due: number, { rate, fixed }: FeeTerms): number {
  if (due <= 0 || rate >= 1) {
    return due;
  }
  return Math.round(((due + fixed) / (1 - rate)) * 100) / 100;
}
