import { PaymentFee, PaymentMethod } from '@app/features/payment-method/interfaces/payment-method.interface';
import { PaymentMethodType } from '@app/shared/enum/payment-method-type.enum';
import { PricingInput } from '../interfaces/pricing.interface';
import { averageFees, brandTermsOf, simulateSale, storeTermsOf, usualInstallmentsOf } from './payment-cost.util';

const fee = (patch: Partial<PaymentFee>): PaymentFee => ({
  type: 'acquirer',
  valueType: 'percentage',
  value: 0,
  brand: null,
  installments: null,
  period: null,
  description: null,
  ...patch,
});

const method = (patch: Partial<PaymentMethod>): PaymentMethod => ({
  id: 'credit',
  name: 'Crédito',
  paymentMethod: PaymentMethodType.CreditCard,
  paymentType: '03',
  maxInstallments: 1,
  acceptedBrands: [],
  fees: [],
  passFeesToCustomer: false,
  settlementDays: 0,
  settlementIntervalDays: 0,
  discount: 0,
  active: true,
  ...patch,
});

const input: PricingInput = {
  cost: 50,
  taxRate: 6,
  cardRate: 0,
  cardFixed: 0,
  fixedExpenseRate: 0,
  commissionRate: 4,
  marginRate: 20,
};

describe('payment cost util', () => {
  const credit = method({
    maxInstallments: 2,
    acceptedBrands: ['elo', 'visa', 'mastercard'],
    fees: [
      fee({ brand: 'visa', installments: 1, value: 2 }),
      fee({ brand: 'visa', installments: 2, value: 4 }),
      fee({ brand: 'mastercard', installments: 1, value: 2 }),
      fee({ brand: 'mastercard', installments: 2, value: 4 }),
      fee({ brand: 'elo', installments: 1, value: 5 }),
      fee({ brand: 'elo', installments: 2, value: 7 }),
    ],
  });

  it('puts together the brands that cost the same', () => {
    expect(brandTermsOf(credit).map(group => group.brands)).toEqual([['visa', 'mastercard'], ['elo']]);
  });

  it('keeps the brands without a fee of their own apart when any brand is accepted', () => {
    const open = method({ fees: [fee({ value: 3 }), fee({ brand: 'elo', value: 5 })] });
    expect(brandTermsOf(open).map(({ brands, terms }) => [brands, terms[0].rate])).toEqual([
      [['elo'], 0.05],
      [[], 0.03],
    ]);
  });

  it('gives a method without brands a single group', () => {
    expect(brandTermsOf(method({ fees: [fee({ type: 'issuance', valueType: 'fixed', value: 3.5 })] }))).toEqual([
      { brands: [], terms: [{ rate: 0, fixed: 3.5 }] },
    ]);
  });

  it('averages the brands by installment count', () => {
    const terms = storeTermsOf(credit);
    expect(terms[0].rate).toBeCloseTo(0.03);
    expect(terms[1].rate).toBeCloseTo(0.05);
  });

  it('costs the store nothing when the customer pays the fees', () => {
    expect(storeTermsOf({ ...credit, passFeesToCustomer: true })).toEqual([
      { rate: 0, fixed: 0 },
      { rate: 0, fixed: 0 },
    ]);
  });

  it('averages the methods, each in its usual installments', () => {
    const slip = method({ id: 'slip', fees: [fee({ type: 'issuance', valueType: 'fixed', value: 4 })] });
    const average = averageFees([credit, slip], { credit: 2 });

    expect(average.rate).toBeCloseTo(0.025);
    expect(average.fixed).toBeCloseTo(2);
  });

  it('has no fees without methods', () => {
    expect(averageFees([], {})).toEqual({ rate: 0, fixed: 0 });
  });

  it('drops a usual count the method no longer allows', () => {
    expect(usualInstallmentsOf(credit, { credit: 12 })).toBe(2);
    expect(usualInstallmentsOf(credit, {})).toBe(1);
  });

  it('takes the fees from the store', () => {
    expect(simulateSale(100, input, method({}), { rate: 0.05, fixed: 0.5 })).toEqual({
      charged: 100,
      fee: 5.5,
      received: 94.5,
      profit: 34.5,
      margin: 34.5,
    });
  });

  it('adds the fees to what the customer pays when they are passed on', () => {
    const sale = simulateSale(100, input, method({ passFeesToCustomer: true }), { rate: 0.05, fixed: 0.5 });
    expect(sale).toEqual({ charged: 105.79, fee: 5.79, received: 100, profit: 40, margin: 40 });
  });

  it("applies the method's discount before the fees", () => {
    const sale = simulateSale(100, input, method({ discount: 10 }), { rate: 0.1, fixed: 0 });
    // 90 - 9 of fee - 9 of tax and commission - 50 of cost.
    expect(sale).toEqual({ charged: 90, fee: 9, received: 81, profit: 22, margin: (22 / 90) * 100 });
  });
});
