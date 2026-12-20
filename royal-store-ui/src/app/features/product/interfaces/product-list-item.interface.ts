import { ProductVariant } from './product.interface';

/** Stock figures of one variant: all the list needs for the Status column. */
export type ProductListVariant = Pick<ProductVariant, 'stockQuantity' | 'minStockQuantity'>;

/** One row of `GET /api/products` (cursor-paged, newest first by creation). The full product comes from `GET /api/products/{id}`. */
export interface ProductListItem {
  id: string;
  name: string;
  coverPhotoUrl?: string | null;
  sku: string;
  categoryId: string;
  categoryName: string;
  categoryColor?: string | null;
  isActive: boolean;
  stockTrack: boolean;
  variants: ProductListVariant[];
  /** Sale price on the default price list; null when the product has none. */
  salePrice: number | null;
  /** Unit cost of the product alone (the composition is never saved into it). */
  baseCostPrice: number;
  /** Total of the linked cost composition, 0 when none: pricing builds on `baseCostPrice` plus this. */
  compositionCost: number;
  /** ISO timestamp of creation; the list is sorted by it, newest first (shown in the table). */
  createdAt: string;
}
