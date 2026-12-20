import { ProductVariant } from './product.interface';

export type StockMovementType =
  | 'opening-balance'
  | 'purchase-entry'
  | 'purchase-cancellation'
  | 'sale-exit'
  | 'adjustment';

/** Reason the API writes on stock typed directly in the product form (not a manual adjustment). */
export const PRODUCT_FORM_REASON = 'product-form';

/** Same limit as the API (`StockMovement.ReasonMaxLength`). */
export const STOCK_REASON_MAX_LENGTH = 200;

/** One row of `GET /api/products/{id}/stock-movements` (cursor-paged, newest first). */
export interface StockMovement {
  id: string;
  variantId: string;
  /** Null when the variant was removed since. */
  variantLabel: string | null;
  type: StockMovementType;
  /** Signed: entries positive, exits negative. */
  quantity: number;
  unitCost: number;
  /** Null when the variant keeps no quantity. */
  variantStockAfter: number | null;
  averageCostBefore: number;
  averageCostAfter: number;
  /** The purchase or sale behind the movement, if any. */
  sourceId: string | null;
  purchaseNumber: number | null;
  reason: string | null;
  /** ISO timestamp. */
  occurredAt: string;
  createdBy: string;
}

/** Body of `POST /api/products/{id}/variants/{variantId}/stock-adjustments`. */
export interface StockAdjustmentRequest {
  countedQuantity: number;
  reason: string;
}

export interface StockAdjustment extends StockAdjustmentRequest {
  variantId: string;
}

/** What a successful adjustment reports: the variant as it now stands. */
export interface StockAdjusted {
  productId: string;
  variant: ProductVariant;
}

/** Movement kinds that set the average cost. */
export type CostHistoryKind = Extract<StockMovementType, 'opening-balance' | 'purchase-entry' | 'purchase-cancellation'>;

/** One event of `GET /api/products/{id}/cost-history`: every line of one purchase folded together. */
export interface CostHistoryPoint {
  occurredAt: string;
  kind: CostHistoryKind;
  sourceId: string | null;
  purchaseNumber: number | null;
  /** Negative for a cancellation. */
  quantity: number;
  /** Quantity-weighted unit cost of the lines. */
  unitCost: number;
  averageCostBefore: number;
  averageCostAfter: number;
}

/** A product's average cost today and the latest events that moved it, oldest first (074 phase 4). */
export interface ProductCostHistory {
  productId: string;
  averageCost: number;
  costFromPurchases: boolean;
  points: CostHistoryPoint[];
}
