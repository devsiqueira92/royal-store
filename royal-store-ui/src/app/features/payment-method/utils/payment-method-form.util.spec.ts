import { PaymentFeeDraft } from '../interfaces/payment-method.interface';
import { feeIssues, isCardCode, newFee, nextFee, normalizeFee, patchFee } from './payment-method-form.util';

const fee = (patch: Partial<PaymentFeeDraft> = {}): PaymentFeeDraft => ({
  ...newFee(true),
  type: 'acquirer',
  valueType: 'percentage',
  value: 2,
  ...patch,
});

describe('payment method form', () => {
  it('accepts a rate per brand and installment count', () => {
    const fees = [
      fee({ brand: 'mastercard', installments: 1, value: 2 }),
      fee({ brand: 'mastercard', installments: 2, value: 2.5 }),
      fee({ brand: 'elo', installments: 1, value: 2.75 }),
      fee({ brand: 'elo', installments: 2, value: 4.75 }),
      fee({ type: 'transaction', valueType: 'fixed', value: 250 }),
    ];
    expect(feeIssues(fees, 2, ['mastercard', 'elo'])).toEqual([null, null, null, null, null]);
  });

  it('points at what the API would refuse', () => {
    const fees = [
      fee({ installments: 3 }),
      fee({ brand: 'visa' }),
      fee({ type: 'bank', value: null }),
      fee({ type: 'issuance', value: 101 }),
      fee({ type: 'lateFine' }),
      fee({ type: 'lateFine', value: 5 }),
    ];
    expect(feeIssues(fees, 2, ['elo'])).toEqual([
      'installmentsTooHigh',
      'brandNotAccepted',
      'valueRequired',
      'percentageTooHigh',
      null,
      'duplicated',
    ]);
  });

  it('tells "other" fees apart by description, and a percentage from a fixed amount', () => {
    const fees = [
      fee({ type: 'other', description: 'Aluguel' }),
      fee({ type: 'other', description: 'Seguro' }),
      fee({ type: 'other', description: 'seguro' }),
      fee({ type: 'acquirer', valueType: 'percentage' }),
      fee({ type: 'acquirer', valueType: 'fixed' }),
    ];
    expect(feeIssues(fees, 1, [])).toEqual([null, null, 'duplicated', null, null]);
  });

  it('drops the brand outside cards', () => {
    expect(isCardCode('03')).toBe(true);
    expect(isCardCode('15')).toBe(false);
    expect(normalizeFee(fee({ brand: 'elo', description: '  ' }), false)).toMatchObject({
      brand: null,
      description: null,
    });
  });

  it('keeps a period only where one applies', () => {
    const interest = patchFee(fee(), { type: 'lateInterest' });
    expect(interest.period).toBe('monthly');
    expect(patchFee(interest, { type: 'lateFine' }).period).toBeNull();
    expect(patchFee(fee(), { type: 'anticipation' }).period).toBeNull();
  });

  it('copies a fee to the next installment count, up to the maximum', () => {
    expect(nextFee(fee({ brand: 'elo', installments: 1 }), 2)).toMatchObject({
      brand: 'elo',
      installments: 2,
      value: null,
    });
    expect(nextFee(fee({ installments: 2 }), 2).installments).toBe(2);
    expect(nextFee(fee(), 2).installments).toBeNull();
  });
});
