import {
  PaymentMethodType,
  paymentMethodTypeDescriptionKey,
  paymentMethodTypeKey,
} from './payment-method-type.enum';
import { toSelectableOptions } from '@app/features/sale/interfaces/payment-method-option.const';

describe('PaymentMethodType', () => {
  it('maps each method to its translation key', () => {
    expect(paymentMethodTypeKey(PaymentMethodType.PixDynamic)).toBe('paymentMethodType.PixDynamic');
    expect(paymentMethodTypeKey(PaymentMethodType.Cash)).toBe('paymentMethodType.Cash');
  });

  it('falls back to Unknown for a missing or unrecognized value', () => {
    expect(paymentMethodTypeKey(null)).toBe('paymentMethodType.Unknown');
    expect(paymentMethodTypeKey(99 as PaymentMethodType)).toBe('paymentMethodType.Unknown');
  });

  it('maps each method to its description key, Unknown when missing', () => {
    expect(paymentMethodTypeDescriptionKey(PaymentMethodType.StoreCredit)).toBe(
      'paymentMethodTypeDescription.StoreCredit',
    );
    expect(paymentMethodTypeDescriptionKey(undefined)).toBe('paymentMethodTypeDescription.Unknown');
  });

  it('labels checkout options with the translation key and skips cashback', () => {
    const options = toSelectableOptions([
      { id: 'a', paymentMethod: PaymentMethodType.PixDynamic, paymentType: '17', discount: 0, active: true },
      { id: 'b', paymentMethod: PaymentMethodType.CashbackOrLoyalty, paymentType: '19', discount: 0, active: true },
      { id: 'c', paymentMethod: PaymentMethodType.CreditCard, paymentType: '03', discount: 0, active: true },
    ]);

    expect(options.map(o => o.label)).toEqual([
      'paymentMethodType.PixDynamic',
      'paymentMethodType.CreditCard',
    ]);
    expect(options.every(o => o.labelIsKey)).toBe(true);
    expect(options[0].icon).toBe('pi pi-bolt');
    expect(options[1].cardType).toBe('credit');
  });
});
