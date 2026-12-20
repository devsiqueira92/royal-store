/** Wire shape of `GET api/dashboard/purchases` (074 phase 4). Months are `yyyy-MM`. */
export interface PurchasesDashboard {
  month: string;
  compareMonth: string;
  /** The month shown is still running: both months stop at `cutOffDay`. */
  isMonthInProgress: boolean;
  cutOffDay: number;
  current: PurchaseKpis;
  previous: PurchaseKpis;
  bySupplier: SupplierPurchase[];
  topProducts: TopPurchasedProduct[];
  /** Today's stock valued at the average cost, whatever the months. */
  inventory: InventoryValue;
}

/** Received purchases only; `total` = items + freight − discount. */
export interface PurchaseKpis {
  total: number;
  purchaseCount: number;
  averagePurchase: number;
  itemsQuantity: number;
  freight: number;
  discount: number;
  supplierCount: number;
}

/** `supplierId` null: purchases without a supplier. */
export interface SupplierPurchase {
  supplierId: string | null;
  supplierName: string | null;
  total: number;
  compareTotal: number;
  purchaseCount: number;
  sharePercentage: number;
}

/** `total` is the line value, before freight and discount. */
export interface TopPurchasedProduct {
  productId: string;
  name: string;
  quantity: number;
  total: number;
  averageLandedCost: number;
}

export interface InventoryValue {
  value: number;
  units: number;
  products: number;
}

/** One line of a ranked dashboard list. */
export interface RankedRow {
  id: string;
  name: string;
  value: number;
  detail: string;
}
