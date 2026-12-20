import { FormArray, FormControl, FormGroup } from '@angular/forms';

/** `draft`: editable, no effect on stock. `received`: in stock and in the average cost. `cancelled`: reversed or dropped. */
export type PurchaseStatus = 'draft' | 'received' | 'cancelled';

/** Which purchases the list shows; `all` sends no status. */
export type PurchaseStatusFilter = PurchaseStatus | 'all';

/** One row of `GET /api/purchases` (cursor-paged, newest purchase date first). */
export interface PurchaseListItem {
  id: string;
  number: number;
  /** `yyyy-MM-dd`. */
  purchaseDate: string;
  supplierId: string | null;
  supplierName: string | null;
  invoiceNumber: string | null;
  status: PurchaseStatus;
  itemCount: number;
  total: number;
  /** ISO timestamp; null until received. */
  receivedAt: string | null;
}

export interface PurchaseItem {
  id: string;
  productId: string;
  variantId: string;
  /** Snapshot taken when the item was added: the product may be renamed or deleted later. */
  productName: string;
  variantLabel: string;
  sku: string;
  quantity: number;
  unitCost: number;
  lineTotal: number;
  /** Share of the freight, set when received. */
  allocatedFreight: number;
  /** Share of the discount, set when received. */
  allocatedDiscount: number;
  /** Unit cost with freight and discount: what enters the average cost. */
  landedUnitCost: number;
}

export interface Purchase {
  id: string;
  number: number;
  supplierId: string | null;
  supplierName: string | null;
  /** `yyyy-MM-dd`. */
  purchaseDate: string;
  invoiceNumber: string | null;
  subtotal: number;
  freight: number;
  discount: number;
  total: number;
  notes: string | null;
  status: PurchaseStatus;
  receivedAt: string | null;
  cancelledAt: string | null;
  version: number;
  items: PurchaseItem[];
  createdAt: string;
  createdBy: string;
}

export interface PurchaseItemRequest {
  variantId: string;
  quantity: number;
  unitCost: number;
}

/** Body of `POST /api/purchases`; the draft's items become exactly `items`. */
export interface PurchaseRequest {
  supplierId: string | null;
  /** `yyyy-MM-dd`. */
  purchaseDate: string;
  invoiceNumber: string | null;
  freight: number;
  discount: number;
  notes: string | null;
  items: PurchaseItemRequest[];
}

/** Body of `PUT /api/purchases/{id}`: the version the screen loaded guards against a concurrent change. */
export interface UpdatePurchaseRequest extends PurchaseRequest {
  id: string;
  version: number;
}

export interface PurchasesFilter {
  status: PurchaseStatus | null;
  supplierId: string | null;
  /** `yyyy-MM-dd`, inclusive. */
  from: string | null;
  /** `yyyy-MM-dd`, inclusive. */
  to: string | null;
}

/** A variant the purchase form can add (`GET /api/purchases/variants`). */
export interface PurchasableVariant {
  productId: string;
  variantId: string;
  productName: string;
  variantLabel: string;
  sku: string;
  barcode: string | null;
  stockTrack: boolean;
  stockQuantity: number | null;
  /** The product's cost today; suggested as the unit cost. */
  currentCost: number;
}

export interface PurchaseStatusChip {
  value: PurchaseStatusFilter;
  labelKey: string;
}

/** One editable line of the draft. Name, label and SKU are display-only. */
export interface PurchaseItemFormControls {
  variantId: FormControl<string>;
  productName: FormControl<string>;
  variantLabel: FormControl<string>;
  sku: FormControl<string>;
  quantity: FormControl<number | null>;
  unitCost: FormControl<number | null>;
}

export interface PurchaseFormControls {
  supplierId: FormControl<string | null>;
  purchaseDate: FormControl<Date | null>;
  invoiceNumber: FormControl<string | null>;
  freight: FormControl<number | null>;
  discount: FormControl<number | null>;
  notes: FormControl<string | null>;
  items: FormArray<FormGroup<PurchaseItemFormControls>>;
}

/** Same limits as the API (`Purchase` constants). */
export const PURCHASE_LIMITS = {
  invoiceNumberMaxLength: 60,
  notesMaxLength: 1000,
  maxItems: 500,
  quantityDecimals: 3,
  /** Typed unit costs are money: two places (the API still reads up to four). */
  unitCostDecimals: 2,
} as const;

/** What the purchase search typed, to seed the quick registration. */
export interface QuickProductSeed {
  name: string;
  barcode: string | null;
}
