import { createActionGroup, emptyProps, props } from '@ngrx/store';
import { CursorPage } from '@app/shared/interfaces/cursor-page.interface';
import { ProductVariant } from '../interfaces/product.interface';
import { ProductCostHistory, StockAdjustment, StockMovement } from '../interfaces/stock-movement.interface';

export const StockMovementActions = createActionGroup({
  source: 'Stock Movement',
  events: {
    /** First page of a product's history; next pages reuse the product. */
    'Load Movements': props<{ productId: string }>(),
    'Load More Movements': emptyProps(),
    'Load Movements Success': props<{ page: CursorPage<StockMovement>; append: boolean }>(),
    'Load Movements Failure': props<{ error: string; append: boolean }>(),
    'Clear Movements': emptyProps(),

    'Load Cost History': props<{ productId: string }>(),
    'Load Cost History Success': props<{ history: ProductCostHistory }>(),
    'Load Cost History Failure': props<{ error: string }>(),

    'Adjust Stock': props<{ productId: string; adjustment: StockAdjustment }>(),
    'Adjust Stock Success': props<{ productId: string; variant: ProductVariant }>(),
    'Adjust Stock Failure': props<{ error: string }>(),
  },
});
