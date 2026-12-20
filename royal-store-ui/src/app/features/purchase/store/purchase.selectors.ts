import { createSelector } from '@ngrx/store';
import { purchaseFeature } from './purchase.reducer';

export const {
  selectList,
  selectSelected,
  selectIsLoadingSelected,
  selectIsSaving,
  selectVariantResults,
  selectIsSearchingVariants,
  selectIsCreatingProduct,
  selectError,
} = purchaseFeature;

export const selectPurchases = createSelector(selectList, list => list.items);
export const selectIsLoadingPurchases = createSelector(selectList, list => list.isLoading);
export const selectIsLoadingMorePurchases = createSelector(selectList, list => list.isLoadingMore);
export const selectPurchasesHasMore = createSelector(selectList, list => list.hasMore);
export const selectPurchasesLoadMoreFailed = createSelector(selectList, list => list.loadMoreFailed);
