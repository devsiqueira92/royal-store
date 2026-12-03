import { CardBrand, PaymentFee } from '../interfaces/payment-method.interface';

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

/** Months the money is brought forward on average: the k-th installment falls due k months after the sale. */
const periodsOf = (fee: PaymentFee, installments: number): number => {
  const averageMonths = (installments + 1) / 2;
  return fee.period === 'monthly' ? averageMonths : fee.period === 'daily' ? averageMonths * DAYS_PER_MONTH : 1;
};

/**
 * What a payment costs in these terms. Mirrors `Payment.FeesFor` on the API, which recomputes it when the
 * sale is registered and refuses a total that does not match. Late charges are not a cost of the sale.
 */
export function feeTermsFor(fees: readonly PaymentFee[], brand: CardBrand | null, installments: number): FeeTerms {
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
    const value = fee.value * periodsOf(fee, installments);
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
