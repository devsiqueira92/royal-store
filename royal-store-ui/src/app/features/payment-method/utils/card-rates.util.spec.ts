import { CardBrand, PaymentFee } from '../interfaces/payment-method.interface';
import {
  parsePastedRates,
  parseRate,
  rateGroupIssues,
  toAcceptedBrands,
  toRateGroups,
  toTableFees,
} from './card-rates.util';

const rate = (brand: CardBrand | null, installments: number | null, value: number): PaymentFee => ({
  type: 'acquirer',
  valueType: 'percentage',
  value,
  brand,
  installments,
  period: null,
  description: null,
});

describe('card rate groups', () => {
  const fees = [
    rate('visa', 1, 3.15),
    rate('visa', 2, 5.39),
    rate('mastercard', 2, 5.39),
    rate('mastercard', 1, 3.15),
    rate('elo', 1, 4.91),
    rate('elo', 2, 6.47),
  ];
  const groups = [
    { brands: ['visa', 'mastercard'], rates: { 1: 3.15, 2: 5.39 } },
    { brands: ['elo'], rates: { 1: 4.91, 2: 6.47 } },
  ];

  it('joins the brands with the same rates and splits them back', () => {
    const loaded = toRateGroups(fees, ['visa', 'mastercard', 'elo']);

    expect(loaded).toEqual(groups);
    expect(toTableFees(loaded, 2)).toHaveLength(6);
    expect(toTableFees(loaded, 2)).toEqual(expect.arrayContaining(fees));
    expect(toAcceptedBrands(loaded)).toEqual(['visa', 'mastercard', 'elo']);
  });

  it('starts with one group for every brand', () => {
    expect(toRateGroups([], [])).toEqual([{ brands: [], rates: {} }]);
    expect(toAcceptedBrands([{ brands: [], rates: {} }])).toEqual([]);
  });

  it('keeps accepting any brand when only some have rates', () => {
    const loaded = toRateGroups(fees, []);
    expect(loaded).toEqual([...groups, { brands: [], rates: {} }]);
    expect(toAcceptedBrands(loaded)).toEqual([]);
  });

  it('keeps accepted brands without rates, and spreads the general rates over a closed list', () => {
    expect(toRateGroups([], ['visa', 'elo'])).toEqual([{ brands: ['visa', 'elo'], rates: {} }]);
    expect(toRateGroups([rate(null, 1, 2), rate('elo', 1, 3)], ['visa', 'elo'])).toEqual([
      { brands: ['visa'], rates: { 1: 2 } },
      { brands: ['elo'], rates: { 1: 3 } },
    ]);
  });

  it('leaves out of the table what it cannot show', () => {
    const others = [
      rate('visa', null, 2),
      { ...rate('visa', 1, 0.4), valueType: 'fixed' as const },
      { ...rate('visa', 1, 1), type: 'bank' as const },
    ];
    expect(toRateGroups(others, [])).toEqual([{ brands: [], rates: {} }]);
  });

  it('does not save rates past the maximum, and saves a free one', () => {
    expect(toTableFees([{ brands: [], rates: { 1: 0, 2: 5, 3: 6 } }], 2)).toEqual([rate(null, 1, 0), rate(null, 2, 5)]);
  });

  it('refuses two groups without brands and rates over 100%', () => {
    const empty = { brands: [], rates: {} };
    expect(rateGroupIssues([empty, empty], 1)).toEqual(['brandsRequired', 'brandsRequired']);
    expect(rateGroupIssues([{ brands: ['visa'], rates: { 1: 101, 2: 3 } }, empty], 2)).toEqual([
      'percentageTooHigh',
      null,
    ]);
    expect(rateGroupIssues([{ brands: ['visa'], rates: { 3: 101 } }], 2)).toEqual([null]);
  });
});

describe('typed and pasted rates', () => {
  it('reads both decimal separators', () => {
    expect([parseRate('3,15'), parseRate('3.15 %'), parseRate('0'), parseRate(''), parseRate('abc')]).toEqual([
      3.15,
      3.15,
      0,
      null,
      null,
    ]);
  });

  const table = 'Pix\nGRÁTIS\nDébito\n1,37%\nCrédito à vista\n3,15%\n2x\n5,39%\n3x 6,12%\n12x\t12,40%';

  it('reads a published table, skipping the other methods', () => {
    const options = { start: 1, maxInstallments: 12, isDebit: false };
    expect(parsePastedRates(table, options)).toEqual({ 1: 3.15, 2: 5.39, 3: 6.12, 12: 12.4 });
    expect(parsePastedRates(table, { ...options, maxInstallments: 2 })).toEqual({ 1: 3.15, 2: 5.39 });
    expect(parsePastedRates(table, { start: 1, maxInstallments: 1, isDebit: true })).toEqual({ 1: 1.37 });
  });

  it('fills down from the focused row with a bare column', () => {
    const options = { start: 2, maxInstallments: 4, isDebit: false };
    expect(parsePastedRates('5,39%\n6,12%\n6,85%\n7,57%', options)).toEqual({ 2: 5.39, 3: 6.12, 4: 6.85 });
  });

  it('leaves a single number to the browser', () => {
    expect(parsePastedRates('5,39%', { start: 1, maxInstallments: 4, isDebit: false })).toBeNull();
  });
});
