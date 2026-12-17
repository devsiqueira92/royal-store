import { PaymentMethodType } from '@app/shared/enum/payment-method-type.enum';
import { PaymentFee } from '../interfaces/payment-method.interface';
import {
  anticipatedMonthsFor,
  chargeFor,
  defaultSettlementFor,
  feeTermsFor,
  guaranteesSettlement,
  NO_FEES,
} from './payment-fees.util';

const fee = (patch: Partial<PaymentFee>): PaymentFee => ({
  type: 'acquirer',
  valueType: 'percentage',
  value: 5,
  brand: null,
  installments: null,
  period: null,
  description: null,
  ...patch,
});

// The same cases as the API's SalePaymentFeeTests: both sides must reach the same figures.
describe('payment fees', () => {
  it('applies the most specific fee of each kind and adds the kinds up', () => {
    const fees = [
      fee({ value: 5 }),
      fee({ value: 4, installments: 2 }),
      fee({ value: 3, brand: 'visa' }),
      fee({ value: 2, brand: 'visa', installments: 2 }),
      fee({ type: 'transaction', valueType: 'fixed', value: 0.4 }),
      fee({ type: 'lateFine', value: 2 }),
      fee({ type: 'lateInterest', value: 1, period: 'monthly' }),
    ];
    const rate = (...args: [Parameters<typeof feeTermsFor>[1], number]): number => feeTermsFor(fees, ...args).rate;

    expect([rate('visa', 2), rate('visa', 3), rate('elo', 2), rate('elo', 1), rate(null, 1)]).toEqual([
      0.02, 0.03, 0.04, 0.05, 0.05,
    ]);
    expect(feeTermsFor(fees, 'visa', 2).fixed).toBe(0.4);
  });

  it('charges a monthly anticipation for the average term', () => {
    const fees = [fee({ type: 'anticipation', value: 2, period: 'monthly' })];
    expect(feeTermsFor(fees, null, 1).rate).toBeCloseTo(0.02);
    expect(feeTermsFor(fees, null, 3).rate).toBeCloseTo(0.04);
  });

  it('charges anticipation only for the months actually brought forward', () => {
    const fees = [fee({ type: 'anticipation', value: 2, period: 'monthly' })];
    const terms = (settlementDays: number, settlementIntervalDays: number) => ({ settlementDays, settlementIntervalDays });

    expect(anticipatedMonthsFor(terms(0, 0), 3)).toBeCloseTo(2);
    expect(anticipatedMonthsFor(terms(30, 30), 3)).toBe(0);
    expect(anticipatedMonthsFor(terms(1, 0), 1)).toBeCloseTo(29 / 30);
    expect(feeTermsFor(fees, null, 3, terms(30, 30)).rate).toBe(0);
    expect(feeTermsFor(fees, null, 1, terms(1, 0)).rate).toBeCloseTo((0.02 * 29) / 30);
  });

  it('starts each type with its usual terms and knows who guarantees them', () => {
    expect(defaultSettlementFor(PaymentMethodType.CreditCard)).toEqual({ settlementDays: 30, settlementIntervalDays: 30 });
    expect(defaultSettlementFor(PaymentMethodType.DebitCard)).toEqual({ settlementDays: 1, settlementIntervalDays: 0 });
    expect(defaultSettlementFor(PaymentMethodType.Cash)).toEqual({ settlementDays: 0, settlementIntervalDays: 0 });
    expect(guaranteesSettlement(PaymentMethodType.CreditCard)).toBe(true);
    expect(guaranteesSettlement(PaymentMethodType.BankSlip)).toBe(false);
    expect(guaranteesSettlement(PaymentMethodType.StoreCard)).toBe(false);
  });

  it('raises the charge so the store is left with the amount due', () => {
    expect(chargeFor(100, { rate: 0.05, fixed: 0.5 })).toBe(105.79);
    expect(chargeFor(100, NO_FEES)).toBe(100);
    expect(chargeFor(0, { rate: 0.05, fixed: 0.5 })).toBe(0);
  });
});
