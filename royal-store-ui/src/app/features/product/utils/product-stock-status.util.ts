import { StockStatus } from '../interfaces/product.interface';
import { ProductListVariant } from '../interfaces/product-list-item.interface';

/** What the status rule reads: a full `Product` and a `ProductListItem` both fit. */
export interface StockStatusSource {
  stockTrack: boolean;
  variants: ProductListVariant[];
}

/** One variant's own status: a variant is never "partial". */
export type VariantStockStatus = Exclude<StockStatus, 'partialStock'>;

export function getVariantStatus(variant: ProductListVariant): VariantStockStatus {
  if (variant.stockQuantity == null) {
    return 'inStock';
  }

  if (variant.stockQuantity <= 0) {
    return 'outOfStock';
  }

  if (variant.minStockQuantity != null && variant.stockQuantity <= variant.minStockQuantity) {
    return 'lowStock';
  }

  return 'inStock';
}

/** What the products table shows: the stock status, or `untracked` when the product doesn't control stock. */
export type StockDisplayStatus = StockStatus | 'untracked';

export function getStockDisplayStatus(product: StockStatusSource): StockDisplayStatus {
  return product.stockTrack ? getStockStatus(product) : 'untracked';
}

/** How many variants are sold out / low, out of how many: the detail under the status tag. */
export interface StockBreakdown {
  total: number;
  soldOut: number;
  low: number;
}

export function getStockBreakdown(product: StockStatusSource): StockBreakdown {
  const statuses = product.variants.map(getVariantStatus);
  return {
    total: statuses.length,
    soldOut: statuses.filter(status => status === 'outOfStock').length,
    low: statuses.filter(status => status === 'lowStock').length,
  };
}

/**
 * Mirrors Product.GetStockStatus() on the API, by priority: every variant sold out → out of stock;
 * some sold out → partial; some at or below the minimum → low; else in stock. Keep both in sync.
 */
export function getStockStatus(product: StockStatusSource): StockStatus {
  if (!product.stockTrack || product.variants.length === 0) {
    return 'inStock';
  }

  const { total, soldOut, low } = getStockBreakdown(product);

  if (soldOut === total) {
    return 'outOfStock';
  }

  if (soldOut > 0) {
    return 'partialStock';
  }

  if (low > 0) {
    return 'lowStock';
  }

  return 'inStock';
}
