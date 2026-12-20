import { createSelector } from '@ngrx/store';
import { stockMovementFeature } from './stock-movement.reducer';

export const {
  selectList,
  selectIsAdjusting,
  selectError,
  selectCostHistory,
  selectIsLoadingCostHistory,
  selectCostHistoryError,
} = stockMovementFeature;

export const selectMovements = createSelector(selectList, list => list.items);
export const selectMovementsProductId = createSelector(selectList, list => list.params ?? null);
export const selectIsLoadingMovements = createSelector(selectList, list => list.isLoading);
export const selectIsLoadingMoreMovements = createSelector(selectList, list => list.isLoadingMore);
export const selectMovementsHasMore = createSelector(selectList, list => list.hasMore);
export const selectMovementsLoadMoreFailed = createSelector(selectList, list => list.loadMoreFailed);
