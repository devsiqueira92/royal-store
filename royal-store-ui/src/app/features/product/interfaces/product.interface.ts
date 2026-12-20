import { FormArray, FormControl, FormGroup } from '@angular/forms';
import { ProductPrice, ProductPriceFormControls } from './price-list.interface';

export interface ProductCategoryOption {
  id: string;
  name: string;
  color?: string;
}

export type StockStatus = 'inStock' | 'lowStock' | 'partialStock' | 'outOfStock';

/** Maps the UI's StockStatus to the backend StockStatus enum (API/RoyalStore.Domain/Catalog/StockStatus.cs). */
export const STOCK_STATUS_API_VALUE: Record<StockStatus, number> = {
  inStock: 0,
  lowStock: 1,
  outOfStock: 2,
  partialStock: 3,
};

export interface SelectOption<T> {
  label: string;
  value: T;
}

/** 0 = Physical product, 1 = Service */
export type ItemType = 0 | 1;

export interface ProductMeasure {
  netWeight?: number | null;
  grossWeight?: number | null;
  width?: number | null;
  height?: number | null;
  length?: number | null;
}

export interface Product {
  id: string;
  tenantId: string;
  type?: number;
  categoryId: string;
  categoryName: string;
  baseCostPrice?: number;
  categoryColor?: string;
  name: string;
  sku: string;
  description?: string;
  unitOfMeasure: string;
  stockTrack: boolean;
  ncm?: string;
  cest?: string;
  origin: string;
  measure: ProductMeasure;
  version: number;
  isActive: boolean;
  coverPhotoUrl?: string;
  photos: ProductPhoto[];
  variants: ProductVariant[];
  supplierId?: string | null;
  supplierName?: string | null;
  /** The only sale prices: one per price list, the default list's always present. */
  prices?: ProductPrice[];
  /** Linked cost composition: added to `baseCostPrice` only when pricing, never saved into it. */
  costCompositionId?: string | null;
  /** The linked composition's lines; their sum is what pricing adds to `baseCostPrice`. */
  costItems?: ProductCostItem[];
  /**
   * Set once a purchase was received (074): `baseCostPrice` is then the weighted average of the purchases and
   * the form no longer changes it; the composition is still added when pricing.
   */
  costFromPurchases?: boolean;
  /** ISO timestamp of creation. */
  createdAt?: string;

  // Fiscal
  taxProfileTemplateId?: string;
  nbs?: string;
  issCode?: string;
  overrideTaxProfile?: boolean;
  defaultCfop?: string;
  icmsCst?: string;
  pisCofinsCst?: string;
  isSelectiveTax?: boolean;
}

export interface ProductPhoto {
  id: string;
  url: string;
  isCover: boolean;
}

/** One line of the product's cost composition, as `GET /api/products/{id}` returns it. */
export interface ProductCostItem {
  id: string;
  description: string;
  value: number;
}

export interface ProductVariant {
  id: string;
  size?: string;
  color?: string;
  optionName?: string;
  sku?: string;
  barcode?: string;
  stockQuantity?: number | null;
  minStockQuantity?: number | null;
}

export interface ProductVariantFormControls {
  id: FormControl<string | null>;
  size: FormControl<string | null>;
  color: FormControl<string | null>;
  optionName: FormControl<string | null>;
  sku: FormControl<string | null>;
  barcode: FormControl<string | null>;
  stockQuantity: FormControl<number | null>;
  minStockQuantity: FormControl<number | null>;
}

export interface ProductFormControls {
  id: FormControl<string | null>;
  type: FormControl<number>;
  categoryId: FormControl<string | null>;
  name: FormControl<string | null>;
  sku: FormControl<string | null>;
  description: FormControl<string | null>;
  /** UI-only: the default-list price while the price table is closed. Sent inside `prices`. */
  basePrice: FormControl<number | null>;
  baseCostPrice: FormControl<number | null>;
  unitOfMeasure: FormControl<string | null>;
  isActive: FormControl<boolean | null>;
  stockTrack: FormControl<boolean | null>;
  supplierId: FormControl<string | null>;
  // Taxes
  taxProfileTemplateId: FormControl<string | null>;
  ncm: FormControl<string | null>;
  origin: FormControl<string | null>;
  nbs: FormControl<string | null>;
  issCode: FormControl<string | null>;

  // Advanced fiscal settings
  overrideTaxProfile: FormControl<boolean>;
  cest: FormControl<string | null>;
  defaultCfop: FormControl<string | null>;
  icmsCst: FormControl<string | null>;
  pisCofinsCst: FormControl<string | null>;
  isSelectiveTax: FormControl<boolean>;

  netWeight: FormControl<number | null>;
  grossWeight: FormControl<number | null>;
  width: FormControl<number | null>;
  height: FormControl<number | null>;
  length: FormControl<number | null>;

  variants: FormArray<FormGroup<ProductVariantFormControls>>;

  /** One group per price list while the price table is open; empty otherwise. */
  prices: FormArray<FormGroup<ProductPriceFormControls>>;

  /** Optional cost composition; pricing builds on `baseCostPrice` plus its total. */
  costCompositionId: FormControl<string | null>;

  /** UI-only mirror of `Product.costFromPurchases`: locks the cost fields. Never sent. */
  costFromPurchases: FormControl<boolean>;
}
