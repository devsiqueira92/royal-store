import { createActionGroup, emptyProps, props } from '@ngrx/store';
import { Product } from '../interfaces/product.interface';
import { ProductListItem } from '../interfaces/product-list-item.interface';
import { CursorPage } from '@app/shared/interfaces/cursor-page.interface';
import { CreateProductRequest } from '../interfaces/create-product-request.interface';
import { UpdateProductRequest } from '../interfaces/update-product-request.interface';
import { GetProductsParams } from '../interfaces/get-products-params.interface';
import {
  GetProductsSummaryParams,
  ProductsSummary,
} from '../interfaces/products-summary.interface';

export const ProductActions = createActionGroup({
  source: 'Product',
  events: {
    // Cursor-paged list (067): Load Products (re)starts it with these filters, Load More Products
    // appends the next page.
    'Load Products': props<{ params?: GetProductsParams }>(),
    'Load More Products': emptyProps(),
    'Load Products Success': props<{
      page: CursorPage<ProductListItem>;
      append: boolean;
    }>(),
    'Load Products Failure': props<{ error: string; append: boolean }>(),
    'Load Products Summary': props<{ params?: GetProductsSummaryParams }>(),
    'Load Products Summary Success': props<{ summary: ProductsSummary }>(),
    'Load Products Summary Failure': props<{ error: string }>(),
    'Load Product': props<{ id: string }>(),
    'Load Product Success': props<{ product: Product }>(),
    'Load Product Failure': props<{ error: string }>(),
    'Create Product': props<{ request: CreateProductRequest }>(),
    'Create Product Success': props<{ product: Product }>(),
    'Create Product Failure': props<{ error: string }>(),
    'Update Product Success': props<{ product: Product }>(),
    'Update Product Failure': props<{ error: string }>(),
    // Enable/disable are applied optimistically so the toggle and the list
    // react at once; the failure carries the id to roll the flag back.
    'Disable Product': props<{ id: string }>(),
    'Disable Product Success': props<{ id: string }>(),
    'Disable Product Failure': props<{ id: string; error: string }>(),
    'Enable Product': props<{ id: string }>(),
    'Enable Product Success': props<{ id: string }>(),
    'Enable Product Failure': props<{ id: string; error: string }>(),
    // Hard delete, applied on success only: the row leaves the list and the summary is refetched.
    'Delete Product': props<{ id: string }>(),
    'Delete Product Success': props<{ id: string }>(),
    'Delete Product Failure': props<{ id: string; error: string }>(),
    // Sends product fields plus variant adds/updates in a single batched
    // call (backend `PUT /api/products/{id}`). Removal is not part of the
    // batch contract: it is applied immediately through the standalone
    // `DELETE /api/products/variants/{variantId}` endpoint.
    'Save Product Edit': props<{
      id: string;
      request: UpdateProductRequest;
    }>(),
    'Remove Product Variant': props<{ variantId: string }>(),
    'Remove Product Variant Success': props<{ variantId: string }>(),
    'Remove Product Variant Failure': props<{ error: string }>(),
    'Clear Selected Product': emptyProps(),
    'Set Selected Label Products': props<{ products: ProductListItem[] }>(),
    'Clear Selected Label Products': emptyProps(),
    // The label pages need full products (barcodes, every price list): fetched by id on entry.
    'Load Label Products': emptyProps(),
    'Load Label Products Success': props<{ products: Product[] }>(),
    'Load Label Products Failure': props<{ error: string }>(),
    // Labels per print line (variant id, or product id when it has no variants).
    'Set Label Quantity': props<{ key: string; quantity: number }>(),
    'Reset Label Quantities': emptyProps(),
    'Set Label Only In Stock': props<{ onlyInStock: boolean }>(),
  },
});
