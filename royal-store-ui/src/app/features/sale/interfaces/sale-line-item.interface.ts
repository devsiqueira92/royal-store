export interface SaleLineItem {
  variantId: string;
  productId: string;
  name: string;
  variantLabel: string;
  variantSize?: string;
  variantColor?: string;
  unitPrice: number;
  quantity: number;
  /** Stock when the item was last added; absent when the product has no stock control (no limit). */
  maxQuantity?: number;
  coverPhotoUrl?: string;

  // Fiscal / IBPT tax data carried from the catalog
  /** NFe origin code as the catalog stores it — a string ("0" = national), never a number. */
  origin: string;
  nationalRate?: number | null;
  federalRate?: number | null;
  importedFederalRate?: number | null;
  stateRate?: number | null;
  municipalRate?: number | null;
}
