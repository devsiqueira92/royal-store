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
    expect(paymentMethodTypeKey(98 as PaymentMethodType)).toBe('paymentMethodType.Unknown');
  });

  it('maps each method to its description key, Unknown when missing', () => {
    expect(paymentMethodTypeDescriptionKey(PaymentMethodType.StoreCredit)).toBe(
      'paymentMethodTypeDescription.StoreCredit',
    );
    expect(paymentMethodTypeDescriptionKey(undefined)).toBe('paymentMethodTypeDescription.Unknown');
  });

  it('labels checkout options with the name the store gave and skips cashback', () => {
    const base = { maxInstallments: 1, acceptedBrands: [], fees: [], passFeesToCustomer: false, settlementDays: 0, settlementIntervalDays: 0, discount: 0, active: true };
    const options = toSelectableOptions([
      { ...base, id: 'a', name: 'Pix da loja', paymentMethod: PaymentMethodType.PixDynamic, paymentType: '17' },
      { ...base, id: 'b', name: 'Cashback', paymentMethod: PaymentMethodType.CashbackOrLoyalty, paymentType: '19' },
      { ...base, id: 'c', name: 'Crédito Visa', paymentMethod: PaymentMethodType.CreditCard, paymentType: '03' },
    ]);

    expect(options.map(o => o.label)).toEqual([
      'Pix da loja',
      'Crédito Visa',
    ]);
    expect(options[0].icon).toBe('pi pi-bolt');
    expect(options[1].cardType).toBe('credit');
  });
});
