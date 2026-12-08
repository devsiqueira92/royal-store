import { Product, ProductVariant } from '../interfaces/product.interface';
import {
  buildLabelPrintItems,
  buildLabelPrintLines,
  filterLabelPrintLines,
  labelQuantityFor,
  MAX_LABEL_QUANTITY,
} from './label-print.util';

const product = (id: string, variants: ProductVariant[] = []): Product =>
  ({ id, name: `Product ${id}`, sku: `SKU-${id}`, variants, prices: [] }) as unknown as Product;

const shirt = product('shirt', [
  { id: 'shirt-p', optionName: 'P', sku: 'SH-P', stockQuantity: 3 },
  { id: 'shirt-m', optionName: 'M', sku: 'SH-M', stockQuantity: null },
  { id: 'shirt-g', optionName: 'G', sku: 'SH-G', stockQuantity: 0 },
]);
const mug = product('mug');

describe('buildLabelPrintLines', () => {
  it('makes one line per variant, defaulting to the stock (1 when untracked)', () => {
    const lines = buildLabelPrintLines([shirt, mug], []);

    expect(lines.map((l) => [l.key, l.defaultQuantity])).toEqual([
      ['shirt-p', 3],
      ['shirt-m', 1],
      ['shirt-g', 0],
      ['mug', 1],
    ]);
    expect(lines[0].product.name).toBe('Product shirt - P');
  });
});

describe('labelQuantityFor', () => {
  const [line] = buildLabelPrintLines([mug], []);

  it('uses the edited amount, else the default', () => {
    expect(labelQuantityFor(line, {})).toBe(1);
    expect(labelQuantityFor(line, { mug: 5 })).toBe(5);
    expect(labelQuantityFor(line, { mug: 0 })).toBe(0);
  });

  it('keeps the amount a whole number in range', () => {
    expect(labelQuantityFor(line, { mug: -2 })).toBe(0);
    expect(labelQuantityFor(line, { mug: 2.7 })).toBe(2);
    expect(labelQuantityFor(line, { mug: 1e6 })).toBe(MAX_LABEL_QUANTITY);
    expect(labelQuantityFor(line, { mug: Number.NaN })).toBe(0);
  });
});

describe('buildLabelPrintItems', () => {
  it('repeats each line by its quantity, keeping the default for untouched lines', () => {
    const items = buildLabelPrintItems([shirt, mug], [], {
      quantities: { 'shirt-p': 1, 'shirt-g': 2, mug: 4 },
    });
    const count = (sku: string) => items.filter((i) => i.product.sku === sku).length;

    expect(count('SH-P')).toBe(1);
    expect(count('SH-M')).toBe(1);
    expect(count('SH-G')).toBe(2);
    expect(count('SKU-mug')).toBe(4);
    expect(new Set(items.map((i) => i.key)).size).toBe(items.length);
  });

  it('without edits prints the previous defaults', () => {
    expect(buildLabelPrintItems([shirt, mug], []).length).toBe(3 + 1 + 0 + 1);
  });
});

describe('only in stock', () => {
  it('flags tracked stock at or below zero as out of stock; untracked counts as in stock', () => {
    const lines = buildLabelPrintLines([shirt, mug], []);
    expect(lines.map((l) => [l.key, l.inStock])).toEqual([
      ['shirt-p', true],
      ['shirt-m', true],
      ['shirt-g', false],
      ['mug', true],
    ]);
    expect(filterLabelPrintLines(lines, true).map((l) => l.key)).toEqual(['shirt-p', 'shirt-m', 'mug']);
    expect(filterLabelPrintLines(lines, false).length).toBe(4);
  });

  it('does not print hidden lines, even with an edited amount', () => {
    const items = buildLabelPrintItems([shirt, mug], [], {
      quantities: { 'shirt-g': 5 },
      onlyInStock: true,
    });
    expect(items.some((i) => i.product.sku === 'SH-G')).toBe(false);
    expect(items.length).toBe(3 + 1 + 1);
  });
});
