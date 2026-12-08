import { createSelector } from '@ngrx/store';
import { productFeature } from './product.reducer';

export const {
  selectProductState,
  selectList,
  selectSelectedProduct,
  selectSelectedLabelProducts,
  selectLabelProducts,
  selectIsLoadingLabelProducts,
  selectLabelQuantities,
  selectLabelOnlyInStock,
  selectSummary,
  selectIsLoading,
  selectError,
} = productFeature;

export const selectAllProducts = createSelector(selectList, list => list.items);
export const selectIsLoadingProducts = createSelector(
  selectList,
  list => list.isLoading,
);
export const selectIsLoadingMoreProducts = createSelector(
  selectList,
  list => list.isLoadingMore,
);
export const selectProductsHasMore = createSelector(
  selectList,
  list => list.hasMore,
);
export const selectProductsLoadMoreFailed = createSelector(
  selectList,
  list => list.loadMoreFailed,
);

export const productVariants = createSelector(
  selectSelectedProduct,
  state => state?.variants,
);
