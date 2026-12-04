import { IbsCbsRule } from '../interfaces/ibs-cbs.interface';
import {
  formatNcm,
  hasGeneralSaleRule,
  inOrderOfUse,
  NCM_PREFIX_PATTERN,
  ncmDigits,
} from './ibs-cbs-rule.util';

const rule = (id: string, over: Partial<IbsCbsRule> = {}): IbsCbsRule => ({
  id,
  operation: 'sale',
  taxProfileTemplateId: null,
  ncmPrefix: null,
  classificationCode: '000001',
  ...over,
});

describe('ibs-cbs-rule util', () => {
  it('accepts an NCM or the beginning of one', () => {
    for (const ncm of ['61', '6109', '6109.10', '6109.10.00', '61091000', ' 6109 ']) {
      expect(NCM_PREFIX_PATTERN.test(ncm)).toBe(true);
    }
    for (const ncm of ['6', '6109100012', '61a9', '6109.', '..']) {
      expect(NCM_PREFIX_PATTERN.test(ncm)).toBe(false);
    }
    expect([ncmDigits('6109.10.00'), ncmDigits(''), ncmDigits(null)]).toEqual(['61091000', null, null]);
    expect(['61', '6109', '610910', '61091000'].map(formatNcm)).toEqual([
      '61',
      '6109',
      '6109.10',
      '6109.10.00',
    ]);
  });

  it('lists the rules in the order they are tried', () => {
    const rules = [
      rule('gift', { operation: 'gift' }),
      rule('all'),
      rule('profile', { taxProfileTemplateId: 'p' }),
      rule('ncm', { ncmPrefix: '6109' }),
      rule('full', { ncmPrefix: '61091000' }),
      rule('both', { ncmPrefix: '6109', taxProfileTemplateId: 'p' }),
    ];

    expect(inOrderOfUse(rules).map(({ id }) => id)).toEqual([
      'full',
      'both',
      'ncm',
      'profile',
      'all',
      'gift',
    ]);
  });

  it('only a sale rule with no conditions covers everything', () => {
    expect(hasGeneralSaleRule([rule('a', { operation: 'gift' }), rule('b', { ncmPrefix: '61' })])).toBe(false);
    expect(hasGeneralSaleRule([rule('a')])).toBe(true);
  });
});
