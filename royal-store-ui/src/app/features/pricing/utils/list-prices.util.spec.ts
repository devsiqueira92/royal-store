import { PriceList } from '@app/features/price-list/interfaces/price-list.interface';
import { PricingInput } from '../interfaces/pricing.interface';
import { pricesByList } from './list-prices.util';

const list = (id: string, patch: Partial<PriceList> = {}): PriceList => ({
  id,
  name: id,
  isDefault: false,
  isActive: true,
  productCount: 0,
  discountPercentage: null,
  basePriceListId: null,
  basePriceListName: null,
  dependentListCount: 0,
  ...patch,
});

const input: PricingInput = {
  cost: 50,
  taxRate: 0,
  cardRate: 0,
  cardFixed: 0,
  fixedExpenseRate: 0,
  commissionRate: 0,
  marginRate: 20,
};

describe('pricesByList', () => {
  const lists = [
    list('pix', { basePriceListId: 'default', discountPercentage: -5 }),
    list('default', { isDefault: true }),
    list('credit', { basePriceListId: 'default', discountPercentage: 8 }),
    list('manual'),
    list('manual-pix', { basePriceListId: 'manual', discountPercentage: -10 }),
    list('old', { isActive: false, basePriceListId: 'default', discountPercentage: -50 }),
  ];

  it('gives the default list the price and the lists based on it their percentage', () => {
    const { updated } = pricesByList(54.92, lists, input);

    // The same amounts as the API's ProductRepricingTests.
    expect(updated.map(row => [row.list.id, row.price])).toEqual([
      ['default', 54.92],
      ['pix', 52.17],
      ['credit', 59.31],
    ]);
  });

  it('tells the margin left on each list', () => {
    expect(pricesByList(100, lists, input).updated.map(row => Math.round(row.margin ?? 0))).toEqual([50, 47, 54]);
  });

  it('names the active lists that are not recalculated', () => {
    expect(pricesByList(100, lists, input).untouched).toEqual(['manual', 'manual-pix']);
  });

  it('follows a list calculated from a calculated list', () => {
    const chained = [...lists, list('wholesale-pix', { basePriceListId: 'pix', discountPercentage: -10 })];

    // Same amounts as the API's ProductRepricingTests: 200 − 5% = 190, then − 10% = 171.
    expect(pricesByList(200, chained, input).updated.map(row => [row.list.id, row.price])).toEqual([
      ['default', 200],
      ['pix', 190],
      ['credit', 216],
      ['wholesale-pix', 171],
    ]);
  });

  it('is empty while the lists are unknown', () => {
    expect(pricesByList(100, [], input)).toEqual({ updated: [], untouched: [] });
  });
});
