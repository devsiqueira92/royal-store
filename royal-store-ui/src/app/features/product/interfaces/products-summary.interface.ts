export interface ProductsSummary {
  stockValue: number;
  /** Same units as `stockValue`, valued at the product cost. */
  stockCost: number;
  totalQuantity: number;
  result: number;
  categoryCount: number;
  /** Same rule as the list's `stockStatus` filter: untracked products count as in stock. */
  inStockCount: number;
  lowStockCount: number;
  outOfStockCount: number;
  /** Some variants sold out while others still have stock. */
  partialStockCount: number;
  /** Same rule as the list's `stagnant` filter. */
  stagnantCount: number;
}

export interface GetProductsSummaryParams {
  categoryId?: string;
  supplierId?: string;
}
