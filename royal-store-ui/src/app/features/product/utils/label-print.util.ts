import { PriceList } from '@app/features/price-list/interfaces/price-list.interface';
import {
  LabelCell,
  LabelElement,
  LabelElementAlignment,
} from '../interfaces/label-format.interface';
import { Product } from '../interfaces/product.interface';
import {
  LabelSampleProduct,
  resolveLabelFieldText,
  toLabelSampleProduct,
} from './label-field.util';
import { DEFAULT_BARCODE_VALUE_FONT_PT } from './label-barcode.util';

/** One physical label to print. */
export interface LabelPrintItem {
  /** Unique per copy (variant id + copy number). */
  key: string;
  product: LabelSampleProduct;
}

/** One element of a label, resolved for a product and placed in mm. */
export interface LabelPrintElement {
  type: LabelElement['type'];
  text: string;
  showValue: boolean;
  /** Element width in mm; sizes the barcode's bars. */
  widthMm: number;
  style: Record<string, string>;
}

/** One label slot on a sheet; `elements` is empty for an unused slot. */
export interface LabelPrintCell {
  key: string;
  style: Record<string, string>;
  elements: LabelPrintElement[];
}

const DEFAULT_FONT_SIZE_PT = 9;

const JUSTIFY: Record<LabelElementAlignment, string> = {
  left: 'flex-start',
  center: 'center',
  right: 'flex-end',
};

/** Untracked stock (`null`) prints one label; otherwise one per unit, none when out of stock. */
const copiesFor = (stockQuantity: number | null | undefined): number =>
  stockQuantity == null ? 1 : Math.max(Math.trunc(stockQuantity), 0);

/** Most labels one line can ask for: keeps a typo from building thousands of pages. */
export const MAX_LABEL_QUANTITY = 999;

/** One row of the quantities step: a product without variants, or one variant. */
export interface LabelPrintLine {
  /** Variant id, or product id when the product has no variants. */
  key: string;
  product: LabelSampleProduct;
  /** Labels printed while the user has not changed the amount. */
  defaultQuantity: number;
  /** False only for a tracked stock at or below zero; untracked stock counts as available. */
  inStock: boolean;
}

/** Labels per line, keyed by `LabelPrintLine.key`. */
export type LabelQuantities = Readonly<Record<string, number>>;

/**
 * One line per variant, defaulting to one label per unit in stock (same rule as the
 * previous print screen); a product without variants is one line with one label.
 */
export const buildLabelPrintLines = (
  products: readonly Product[],
  priceLists: readonly PriceList[],
): LabelPrintLine[] =>
  products.flatMap((product) =>
    product.variants.length === 0
      ? [
          {
            key: product.id,
            product: toLabelSampleProduct(product, priceLists),
            defaultQuantity: 1,
            inStock: true,
          },
        ]
      : product.variants.map((variant) => ({
          key: variant.id,
          product: toLabelSampleProduct(product, priceLists, variant),
          defaultQuantity: copiesFor(variant.stockQuantity),
          inStock: variant.stockQuantity == null || variant.stockQuantity > 0,
        })),
  );

/** With `onlyInStock`, drops the lines whose tracked stock is gone. */
export const filterLabelPrintLines = (
  lines: readonly LabelPrintLine[],
  onlyInStock: boolean,
): LabelPrintLine[] => (onlyInStock ? lines.filter((line) => line.inStock) : [...lines]);

export interface LabelPrintOptions {
  /** Amounts set on the quantities step; missing lines use their default. */
  quantities?: LabelQuantities;
  /** Leave out the lines without stock (they print nothing). */
  onlyInStock?: boolean;
}

/** The amount the user typed for `line`, or its default; always a whole number in range. */
export const labelQuantityFor = (line: LabelPrintLine, quantities: LabelQuantities): number => {
  const quantity = quantities[line.key] ?? line.defaultQuantity;
  return Number.isFinite(quantity)
    ? Math.min(Math.max(Math.trunc(quantity), 0), MAX_LABEL_QUANTITY)
    : 0;
};

/** Every physical label to print: each line repeated by its quantity. */
export const buildLabelPrintItems = (
  products: readonly Product[],
  priceLists: readonly PriceList[],
  { quantities = {}, onlyInStock = false }: LabelPrintOptions = {},
): LabelPrintItem[] =>
  filterLabelPrintLines(buildLabelPrintLines(products, priceLists), onlyInStock).flatMap((line) =>
    Array.from({ length: labelQuantityFor(line, quantities) }, (_, copy) => ({
      key: `${line.key}-${copy}`,
      product: line.product,
    })),
  );

/** Splits `items` into sheets of `perPage` labels. */
export const paginateLabelItems = (
  items: readonly LabelPrintItem[],
  perPage: number,
): LabelPrintItem[][] => {
  if (perPage <= 0) {
    return [];
  }
  const pages: LabelPrintItem[][] = [];
  for (let i = 0; i < items.length; i += perPage) {
    pages.push(items.slice(i, i + perPage));
  }
  return pages;
};

/** Template elements filled with `product`'s data, positioned in real millimetres. */
export const toLabelPrintElements = (
  elements: readonly LabelElement[],
  product: LabelSampleProduct,
): LabelPrintElement[] =>
  elements.map((element) => {
    const isBarcode = element.type === 'barcode';
    const alignment = element.alignment ?? (isBarcode ? 'center' : 'left');
    const fontSize =
      element.fontSize ?? (isBarcode ? DEFAULT_BARCODE_VALUE_FONT_PT : DEFAULT_FONT_SIZE_PT);
    return {
      type: element.type,
      text: resolveLabelFieldText(element.field, product, element.showLabel ?? true),
      showValue: !!element.showValue,
      widthMm: element.width,
      style: {
        left: `${element.x}mm`,
        top: `${element.y}mm`,
        width: `${element.width}mm`,
        height: `${element.height}mm`,
        'font-size': `${fontSize}pt`,
        'font-weight': element.fontWeight === 'bold' ? '700' : '400',
        'text-align': alignment,
        // Barcodes stack bars and digits in a column: centre them vertically.
        'justify-content': isBarcode ? 'center' : JUSTIFY[alignment],
      },
    };
  });

/** Position of a label slot on its sheet, in mm. */
export const labelCellStyle = (cell: LabelCell): Record<string, string> => ({
  left: `${cell.x}mm`,
  top: `${cell.y}mm`,
  width: `${cell.width}mm`,
  height: `${cell.height}mm`,
});
