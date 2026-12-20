import { createFeature, createReducer, on } from '@ngrx/store';
import { initialPagedListState, pagedList, PagedListState } from '@app/shared/utils/paged-list-state.util';
import { ProductCostHistory, StockMovement } from '../interfaces/stock-movement.interface';
import { StockMovementActions } from './stock-movement.actions';

export interface StockMovementState {
  /** `params` is the product whose history is shown. */
  list: PagedListState<StockMovement, string>;
  isAdjusting: boolean;
  error: string | null;
  costHistory: ProductCostHistory | null;
  isLoadingCostHistory: boolean;
  costHistoryError: string | null;
}

export const initialStockMovementState: StockMovementState = {
  list: initialPagedListState<StockMovement, string>(),
  isAdjusting: false,
  error: null,
  costHistory: null,
  isLoadingCostHistory: false,
  costHistoryError: null,
};

export const stockMovementFeature = createFeature({
  name: 'stockMovement',
  reducer: createReducer(
    initialStockMovementState,
    on(StockMovementActions.loadMovements, (state, { productId }): StockMovementState => ({
      ...state,
      // Another product's rows never show under this one while its first page loads.
      list: pagedList.firstPageRequested(
        state.list.params === productId ? state.list : { ...state.list, items: [] },
        productId,
      ),
      error: null,
    })),
    on(StockMovementActions.loadMoreMovements, (state): StockMovementState => ({
      ...state,
      list: pagedList.nextPageRequested(state.list),
    })),
    on(StockMovementActions.loadMovementsSuccess, (state, { page, append }): StockMovementState => ({
      ...state,
      list: pagedList.pageLoaded(state.list, page, append),
    })),
    on(StockMovementActions.loadMovementsFailure, (state, { error, append }): StockMovementState => ({
      ...state,
      list: pagedList.pageFailed(state.list, append),
      error,
    })),
    on(StockMovementActions.clearMovements, (): StockMovementState => initialStockMovementState),

    on(StockMovementActions.loadCostHistory, (state, { productId }): StockMovementState => ({
      ...state,
      // Another product's history never shows under this one while it loads.
      costHistory: state.costHistory?.productId === productId ? state.costHistory : null,
      isLoadingCostHistory: true,
      costHistoryError: null,
    })),
    on(StockMovementActions.loadCostHistorySuccess, (state, { history }): StockMovementState => ({
      ...state,
      costHistory: history,
      isLoadingCostHistory: false,
    })),
    on(StockMovementActions.loadCostHistoryFailure, (state, { error }): StockMovementState => ({
      ...state,
      isLoadingCostHistory: false,
      costHistoryError: error,
    })),

    on(StockMovementActions.adjustStock, (state): StockMovementState => ({ ...state, isAdjusting: true, error: null })),
    on(StockMovementActions.adjustStockSuccess, (state): StockMovementState => ({ ...state, isAdjusting: false })),
    on(StockMovementActions.adjustStockFailure, (state, { error }): StockMovementState => ({
      ...state,
      isAdjusting: false,
      error,
    })),
  ),
});
