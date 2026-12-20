import { createFeature, createReducer, on } from '@ngrx/store';
import { initialPagedListState, pagedList, PagedListState } from '@app/shared/utils/paged-list-state.util';
import { PurchasableVariant, Purchase, PurchaseListItem, PurchasesFilter } from '../interfaces/purchase.interface';
import { PurchaseActions } from './purchase.actions';

export interface PurchaseState {
  list: PagedListState<PurchaseListItem, PurchasesFilter>;
  /** The purchase open in the editor; null while creating. */
  selected: Purchase | null;
  isLoadingSelected: boolean;
  /** A save, receive, cancel or delete in flight; apart from the loads so nothing on screen blanks. */
  isSaving: boolean;
  variantResults: PurchasableVariant[];
  isSearchingVariants: boolean;
  /** A product being registered from the purchase screen. */
  isCreatingProduct: boolean;
  error: string | null;
}

export const initialPurchaseState: PurchaseState = {
  list: initialPagedListState<PurchaseListItem, PurchasesFilter>(),
  selected: null,
  isLoadingSelected: false,
  isSaving: false,
  variantResults: [],
  isSearchingVariants: false,
  isCreatingProduct: false,
  error: null,
};

/** A written purchase replaces its row, so the list is right when the user goes back to it. */
const replaceRow = (state: PurchaseState, purchase: Purchase): PurchaseState['list'] => ({
  ...state.list,
  items: state.list.items.map(row =>
    row.id === purchase.id
      ? {
          ...row,
          purchaseDate: purchase.purchaseDate,
          supplierId: purchase.supplierId,
          supplierName: purchase.supplierName,
          invoiceNumber: purchase.invoiceNumber,
          status: purchase.status,
          itemCount: purchase.items.length,
          total: purchase.total,
          receivedAt: purchase.receivedAt,
        }
      : row,
  ),
});

const written = (state: PurchaseState, { purchase }: { purchase: Purchase }): PurchaseState => ({
  ...state,
  selected: purchase,
  list: replaceRow(state, purchase),
  isSaving: false,
});

export const purchaseFeature = createFeature({
  name: 'purchase',
  reducer: createReducer(
    initialPurchaseState,
    on(PurchaseActions.loadPurchases, (state, { filter }): PurchaseState => ({
      ...state,
      list: pagedList.firstPageRequested(state.list, filter),
      error: null,
    })),
    on(PurchaseActions.loadMorePurchases, (state): PurchaseState => ({
      ...state,
      list: pagedList.nextPageRequested(state.list),
    })),
    on(PurchaseActions.loadPurchasesSuccess, (state, { page, append }): PurchaseState => ({
      ...state,
      list: pagedList.pageLoaded(state.list, page, append),
    })),
    on(PurchaseActions.loadPurchasesFailure, (state, { error, append }): PurchaseState => ({
      ...state,
      list: pagedList.pageFailed(state.list, append),
      error,
    })),

    on(PurchaseActions.loadPurchase, (state): PurchaseState => ({
      ...state,
      selected: null,
      isLoadingSelected: true,
      error: null,
    })),
    on(PurchaseActions.loadPurchaseSuccess, (state, { purchase }): PurchaseState => ({
      ...state,
      selected: purchase,
      isLoadingSelected: false,
    })),
    on(PurchaseActions.loadPurchaseFailure, (state, { error }): PurchaseState => ({
      ...state,
      isLoadingSelected: false,
      error,
    })),
    on(PurchaseActions.clearSelectedPurchase, (state): PurchaseState => ({
      ...state,
      selected: null,
      variantResults: [],
    })),

    on(
      PurchaseActions.createPurchase,
      PurchaseActions.updatePurchase,
      PurchaseActions.receivePurchase,
      PurchaseActions.cancelPurchase,
      PurchaseActions.deletePurchase,
      (state): PurchaseState => ({ ...state, isSaving: true, error: null }),
    ),
    on(
      PurchaseActions.createPurchaseSuccess,
      PurchaseActions.updatePurchaseSuccess,
      PurchaseActions.receivePurchaseSuccess,
      PurchaseActions.cancelPurchaseSuccess,
      written,
    ),
    on(PurchaseActions.deletePurchaseSuccess, (state, { id }): PurchaseState => ({
      ...state,
      selected: state.selected?.id === id ? null : state.selected,
      list: { ...state.list, items: state.list.items.filter(row => row.id !== id) },
      isSaving: false,
    })),
    on(
      PurchaseActions.createPurchaseFailure,
      PurchaseActions.updatePurchaseFailure,
      PurchaseActions.receivePurchaseFailure,
      PurchaseActions.cancelPurchaseFailure,
      PurchaseActions.deletePurchaseFailure,
      (state, { error }): PurchaseState => ({ ...state, isSaving: false, error }),
    ),

    on(PurchaseActions.quickCreateProduct, (state): PurchaseState => ({ ...state, isCreatingProduct: true, error: null })),
    on(PurchaseActions.quickCreateProductSuccess, (state): PurchaseState => ({ ...state, isCreatingProduct: false })),
    on(PurchaseActions.quickCreateProductFailure, (state, { error }): PurchaseState => ({
      ...state,
      isCreatingProduct: false,
      error,
    })),
    on(PurchaseActions.searchVariants, (state): PurchaseState => ({ ...state, isSearchingVariants: true })),
    on(PurchaseActions.searchVariantsSuccess, (state, { variants }): PurchaseState => ({
      ...state,
      variantResults: variants,
      isSearchingVariants: false,
    })),
    on(PurchaseActions.searchVariantsFailure, (state, { error }): PurchaseState => ({
      ...state,
      variantResults: [],
      isSearchingVariants: false,
      error,
    })),
  ),
});
