import { createFeature, createReducer, on } from '@ngrx/store';
import { Product } from '../interfaces/product.interface';
import { ProductListItem } from '../interfaces/product-list-item.interface';
import { GetProductsParams } from '../interfaces/get-products-params.interface';
import { ProductsSummary } from '../interfaces/products-summary.interface';
import { ProductActions } from './product.actions';
import { ServiceActions } from './service.actions';
import {
  initialPagedListState,
  pagedList,
  PagedListState,
} from '@app/shared/utils/paged-list-state.util';
import { toProductListItem } from '../utils/product-list-item.util';

export interface ProductState {
  /** Products list, cursor-paged for infinite scroll (067). */
  list: PagedListState<ProductListItem, GetProductsParams>;
  selectedProduct: Product | null;
  /** Rows ticked in the products table. */
  selectedLabelProducts: ProductListItem[];
  /** Full products for the ticked rows, fetched when a label page opens. */
  labelProducts: Product[];
  isLoadingLabelProducts: boolean;
  /**
   * Labels to print per line, edited on the quantities step. A line without an entry
   * prints its default amount (see `buildLabelPrintLines`).
   */
  labelQuantities: Record<string, number>;
  /** Quantities step switch: list and print only the lines that have stock. */
  labelOnlyInStock: boolean;
  summary: ProductsSummary | null;
  /** Product drawer: loading one product or saving it. The list has its own flags. */
  isLoading: boolean;
  error: string | null;
}

export const initialProductState: ProductState = {
  list: initialPagedListState<ProductListItem, GetProductsParams>(),
  selectedProduct: null,
  selectedLabelProducts: [],
  labelProducts: [],
  isLoadingLabelProducts: false,
  labelQuantities: {},
  labelOnlyInStock: false,
  summary: null,
  isLoading: false,
  error: null,
};

/** Applies `change` to the list row of `id`, when it is loaded. */
function updateListItem(
  list: ProductState['list'],
  id: string,
  change: (item: ProductListItem) => ProductListItem,
): ProductState['list'] {
  return list.items.some(item => item.id === id)
    ? { ...list, items: list.items.map(item => (item.id === id ? change(item) : item)) }
    : list;
}

function setActive(state: ProductState, id: string, isActive: boolean): ProductState {
  return {
    ...state,
    list: updateListItem(state.list, id, item => ({ ...item, isActive })),
    selectedProduct:
      state.selectedProduct?.id === id
        ? { ...state.selectedProduct, isActive }
        : state.selectedProduct,
    isLoading: false,
  };
}

export const productFeature = createFeature({
  name: 'product',
  reducer: createReducer(
    initialProductState,

    on(ProductActions.loadProducts, (state, { params }): ProductState => ({
      ...state,
      list: pagedList.firstPageRequested(state.list, params),
      error: null,
    })),

    on(ProductActions.loadMoreProducts, (state): ProductState => ({
      ...state,
      list: pagedList.nextPageRequested(state.list),
    })),

    on(ProductActions.loadProductsSuccess, (state, { page, append }): ProductState => ({
      ...state,
      list: pagedList.pageLoaded(state.list, page, append),
    })),

    on(ProductActions.loadProductsFailure, (state, { error, append }): ProductState => ({
      ...state,
      list: pagedList.pageFailed(state.list, append),
      error,
    })),

    // Summary is a lightweight counters widget — it doesn't share the list's
    // loading flags, so refetching it never flips the table into a loading
    // state.
    on(
      ProductActions.loadProductsSummarySuccess,
      (state, { summary }): ProductState => ({
        ...state,
        summary,
      }),
    ),

    on(
      ProductActions.loadProductsSummaryFailure,
      (state, { error }): ProductState => ({
        ...state,
        error,
      }),
    ),

    on(ProductActions.loadProduct, (state): ProductState => ({
      ...state,
      isLoading: true,
      error: null,
    })),

    on(
      ProductActions.loadProductSuccess,
      (state, { product }): ProductState => ({
        ...state,
        selectedProduct: product,
        isLoading: false,
      }),
    ),

    on(ProductActions.loadProductFailure, (state, { error }): ProductState => ({
      ...state,
      isLoading: false,
      error,
    })),

    on(
      ProductActions.createProduct,
      ServiceActions.createService,
      (state): ProductState => ({
        ...state,
        isLoading: true,
        error: null,
      }),
    ),

    // The list is sorted by creation, newest first: a new item goes on top.
    on(
      ProductActions.createProductSuccess,
      ServiceActions.createServiceSuccess,
      (state, { product }): ProductState => ({
        ...state,
        list: {
          ...state.list,
          items: [toProductListItem(product), ...state.list.items],
        },
        isLoading: false,
      }),
    ),

    on(
      ProductActions.createProductFailure,
      ServiceActions.createServiceFailure,
      (state, { error }): ProductState => ({
        ...state,
        isLoading: false,
        error,
      }),
    ),

    on(
      ProductActions.saveProductEdit,
      ServiceActions.saveServiceEdit,
      (state): ProductState => ({
        ...state,
        isLoading: true,
        error: null,
      }),
    ),

    on(
      ProductActions.updateProductSuccess,
      ServiceActions.updateServiceSuccess,
      (state, { product }): ProductState => ({
        ...state,
        // Sorted by creation: an edit keeps the row where it is.
        list: updateListItem(state.list, product.id, () => toProductListItem(product)),
        selectedProduct:
          state.selectedProduct?.id === product.id
            ? product
            : state.selectedProduct,
        isLoading: false,
      }),
    ),

    on(
      ProductActions.updateProductFailure,
      ServiceActions.updateServiceFailure,
      (state, { error }): ProductState => ({
        ...state,
        isLoading: false,
        error,
      }),
    ),

    // List rows carry no variant ids: the row is refreshed by the save that
    // follows (updateProductSuccess).
    on(
      ProductActions.removeProductVariantSuccess,
      (state, { variantId }): ProductState => ({
        ...state,
        selectedProduct: state.selectedProduct
          ? {
              ...state.selectedProduct,
              variants: (state.selectedProduct.variants ?? []).filter(
                v => v.id !== variantId,
              ),
            }
          : null,
        error: null,
      }),
    ),

    on(
      ProductActions.removeProductVariantFailure,
      (state, { error }): ProductState => ({
        ...state,
        error,
      }),
    ),

    on(ProductActions.disableProductSuccess, (state, { id }) =>
      setActive(state, id, false),
    ),

    on(ProductActions.enableProductSuccess, (state, { id }) =>
      setActive(state, id, true),
    ),

    on(ProductActions.deleteProductSuccess, (state, { id }): ProductState => ({
      ...state,
      list: { ...state.list, items: state.list.items.filter(item => item.id !== id) },
      selectedProduct: state.selectedProduct?.id === id ? null : state.selectedProduct,
      selectedLabelProducts: state.selectedLabelProducts.filter(item => item.id !== id),
      error: null,
    })),

    on(ProductActions.deleteProductFailure, (state, { error }): ProductState => ({
      ...state,
      error,
    })),

    on(
      ProductActions.disableProductFailure,
      ProductActions.enableProductFailure,
      (state, { error }) => ({
        ...state,
        isLoading: false,
        error,
      }),
    ),

    on(ProductActions.clearSelectedProduct, (state): ProductState => ({
      ...state,
      selectedProduct: null,
    })),

    on(
      ProductActions.setSelectedLabelProducts,
      (state, { products }): ProductState => ({
        ...state,
        selectedLabelProducts: products,
      }),
    ),

    on(
      ProductActions.clearSelectedLabelProducts,
      (state): ProductState => ({
        ...state,
        selectedLabelProducts: [],
        labelProducts: [],
        labelQuantities: {},
        labelOnlyInStock: false,
      }),
    ),

    on(
      ProductActions.setLabelQuantity,
      (state, { key, quantity }): ProductState => ({
        ...state,
        labelQuantities: { ...state.labelQuantities, [key]: quantity },
      }),
    ),

    on(ProductActions.resetLabelQuantities, (state): ProductState => ({
      ...state,
      labelQuantities: {},
    })),

    on(
      ProductActions.setLabelOnlyInStock,
      (state, { onlyInStock }): ProductState => ({
        ...state,
        labelOnlyInStock: onlyInStock,
      }),
    ),

    on(ProductActions.loadLabelProducts, (state): ProductState => ({
      ...state,
      isLoadingLabelProducts: true,
    })),

    on(
      ProductActions.loadLabelProductsSuccess,
      (state, { products }): ProductState => ({
        ...state,
        labelProducts: products,
        isLoadingLabelProducts: false,
      }),
    ),

    on(
      ProductActions.loadLabelProductsFailure,
      (state, { error }): ProductState => ({
        ...state,
        labelProducts: [],
        isLoadingLabelProducts: false,
        error,
      }),
    ),
  ),
});
