import { CardBrand, PaymentMethod } from '@app/features/payment-method/interfaces/payment-method.interface';
import { installmentCounts } from '@app/features/payment-method/utils/card-rates.util';
import { chargeFor, FeeTerms, feeTermsFor, NO_FEES } from '@app/features/payment-method/utils/payment-fees.util';
import { CARD_BRANDS } from '@app/features/payment-method/utils/payment-method-form.util';
import { PricingInput, SaleSimulation } from '../interfaces/pricing.interface';

/** Brands a method charges the same for, whatever the installments. */
export interface BrandTerms {
  /** Empty stands for every brand not in another group, and for methods that are not a card. */
  brands: CardBrand[];
  /** Fees by installment count: the first item is 1x. */
  terms: FeeTerms[];
}

const roundMoney = (value: number): number => Math.round(value * 100) / 100;

/** The method's fees by brand, with the brands that cost the same together. */
export function brandTermsOf(method: PaymentMethod): BrandTerms[] {
  const counts = installmentCounts(method.maxInstallments);
  const termsOf = (brand: CardBrand | null): FeeTerms[] =>
    counts.map(count => feeTermsFor(method.fees, brand, count, method));

  const accepted = method.acceptedBrands;
  const named = CARD_BRANDS.filter(brand =>
    accepted.length ? accepted.includes(brand) : method.fees.some(fee => fee.brand === brand),
  );

  const groups = new Map<string, BrandTerms>();
  // Without a closed list, the brands that have no fee of their own come last, as one group.
  for (const brand of accepted.length ? named : [...named, null]) {
    const terms = termsOf(brand);
    const key = brand ? JSON.stringify(terms) : 'others';
    const group = groups.get(key);
    if (group && brand) {
      group.brands.push(brand);
    } else {
      groups.set(key, { brands: brand ? [brand] : [], terms });
    }
  }
  return [...groups.values()];
}

/**
 * What the method costs the store in each installment count: the mean of its brands, or nothing when the
 * customer pays the fees.
 */
export function storeTermsOf(method: PaymentMethod): FeeTerms[] {
  const groups = brandTermsOf(method);
  const weights = groups.map(group => group.brands.length || 1);
  const total = weights.reduce((sum, weight) => sum + weight, 0);
  const mean = (valueOf: (group: BrandTerms) => number): number =>
    groups.reduce((sum, group, index) => sum + valueOf(group) * weights[index], 0) / total;

  return installmentCounts(method.maxInstallments).map((_, index) =>
    method.passFeesToCustomer
      ? NO_FEES
      : { rate: mean(group => group.terms[index].rate), fixed: mean(group => group.terms[index].fixed) },
  );
}

/** The count the store usually sells in, within what the method still allows; 1x until it is chosen. */
export const usualInstallmentsOf = (method: PaymentMethod, usual: Readonly<Record<string, number>>): number =>
  Math.min(usual[method.id] ?? 1, method.maxInstallments);

/** Average fee of a sale: the plain mean of the methods, each in its usual installments. */
export function averageFees(
  methods: readonly PaymentMethod[],
  usual: Readonly<Record<string, number>>,
): FeeTerms {
  if (!methods.length) {
    return NO_FEES;
  }

  const terms = methods.map(method => storeTermsOf(method)[usualInstallmentsOf(method, usual) - 1]);
  return {
    rate: terms.reduce((sum, { rate }) => sum + rate, 0) / terms.length,
    fixed: terms.reduce((sum, { fixed }) => sum + fixed, 0) / terms.length,
  };
}

/** What is left of one unit sold alone at `price`, with the method's own fees instead of the average. */
export function simulateSale(
  price: number,
  input: PricingInput,
  method: Pick<PaymentMethod, 'discount' | 'passFeesToCustomer'>,
  terms: FeeTerms,
): SaleSimulation {
  const due = roundMoney(price * (1 - method.discount / 100));
  const charged = method.passFeesToCustomer ? chargeFor(due, terms) : due;
  const fee = method.passFeesToCustomer
    ? roundMoney(charged - due)
    : roundMoney(charged * terms.rate + terms.fixed);
  const received = roundMoney(charged - fee);
  const deductions = input.taxRate + input.fixedExpenseRate + input.commissionRate;
  const profit = roundMoney(received - (due * deductions) / 100 - input.cost);

  return { charged, fee, received, profit, margin: due > 0 ? (profit / due) * 100 : 0 };
}
