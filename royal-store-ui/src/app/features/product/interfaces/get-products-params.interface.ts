import { StockStatus } from './product.interface';

export interface GetProductsParams {
  isActive?: boolean;
  categoryId?: string;
  stockStatus?: StockStatus;
  supplierId?: string;
  search?: string;
  /** Stock on hand and no sale in the last 30 days (same rule as the dashboard card). */
  stagnant?: boolean;
}
