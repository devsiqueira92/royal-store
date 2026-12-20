import { Product } from '../interfaces/product.interface';
import { ProductListItem } from '../interfaces/product-list-item.interface';
import { defaultSalePrice } from './product-price-form.util';

/** The list row of a product just created or saved, so the table updates without a refetch. */
export function toProductListItem(product: Product): ProductListItem {
  return {
    id: product.id,
    name: product.name,
    coverPhotoUrl: product.coverPhotoUrl ?? null,
    sku: product.sku,
    categoryId: product.categoryId,
    categoryName: product.categoryName,
    categoryColor: product.categoryColor ?? null,
    isActive: product.isActive,
    stockTrack: product.stockTrack,
    variants: product.variants.map(({ stockQuantity, minStockQuantity }) => ({
      stockQuantity,
      minStockQuantity,
    })),
    salePrice: defaultSalePrice(product),
    baseCostPrice: product.baseCostPrice ?? 0,
    compositionCost: (product.costItems ?? []).reduce((sum, item) => sum + item.value, 0),
    createdAt: product.createdAt ?? new Date().toISOString(),
  };
}
