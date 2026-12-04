/** Filters of the POS catalog; all optional, combined with AND. */
export interface GetPosProductsParams {
  categoryId?: string;
  /** Leaves out sold-out variants; items without stock control always come. */
  inStockOnly?: boolean;
  /** Part of the name, SKU or barcode. */
  search?: string;
}
