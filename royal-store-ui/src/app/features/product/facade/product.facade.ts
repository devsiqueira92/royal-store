import { computed, inject, Injectable, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { Store } from '@ngrx/store';
import { Actions, ofType } from '@ngrx/effects';
import { combineLatest, debounceTime, map, skip } from 'rxjs';
import { ServiceActions } from '../store/service.actions';
import { CreateProductRequest } from '../interfaces/create-product-request.interface';
import { UpdateProductRequest } from '../interfaces/update-product-request.interface';
import { GetProductsParams } from '../interfaces/get-products-params.interface';
import { GetProductsSummaryParams } from '../interfaces/products-summary.interface';
import { Product, StockStatus } from '../interfaces/product.interface';
import { ProductActions } from '../store/product.actions';
import {
  selectAllProducts,
  selectIsLoadingProducts,
  selectIsLoadingMoreProducts,
  selectProductsHasMore,
  selectProductsLoadMoreFailed,
  selectSelectedProduct,
  selectSelectedLabelProducts,
  selectLabelProducts,
  selectLabelQuantities,
  selectLabelOnlyInStock,
  selectIsLoadingLabelProducts,
  selectSummary,
  selectIsLoading,
  selectError,
  productVariants,
} from '../store/product.selectors';
import { ProductListItem } from '../interfaces/product-list-item.interface';

@Injectable({
  providedIn: 'root',
})
export class ProductFacade {
  private store = inject(Store);
  private readonly actions$ = inject(Actions);

  /** Rows of the products list loaded so far (cursor-paged). */
  products$ = this.store.select(selectAllProducts);
  isLoadingProducts$ = this.store.select(selectIsLoadingProducts);
  isLoadingMoreProducts$ = this.store.select(selectIsLoadingMoreProducts);
  productsHasMore$ = this.store.select(selectProductsHasMore);
  productsLoadMoreFailed$ = this.store.select(selectProductsLoadMoreFailed);
  selectedProduct$ = this.store.select(selectSelectedProduct);
  /** Rows ticked in the table. */
  selectedLabelProducts$ = this.store.select(selectSelectedLabelProducts);
  /** Full products of the ticked rows; filled by `loadLabelProducts()`. */
  labelProducts$ = this.store.select(selectLabelProducts);
  /** Labels per print line edited on the quantities step; missing lines use their default. */
  labelQuantities$ = this.store.select(selectLabelQuantities);
  labelOnlyInStock$ = this.store.select(selectLabelOnlyInStock);
  isLoadingLabelProducts$ = this.store.select(selectIsLoadingLabelProducts);
  summary$ = this.store.select(selectSummary);
  productVariants$ = this.store.select(productVariants);
  isLoading$ = this.store.select(selectIsLoading);
  error$ = this.store.select(selectError);

  /** Emits the item once a product or service create/update has succeeded on the API. */
  saved$ = this.actions$.pipe(
    ofType(
      ProductActions.createProductSuccess,
      ProductActions.updateProductSuccess,
      ServiceActions.createServiceSuccess,
      ServiceActions.updateServiceSuccess,
    ),
    map(({ product }) => product),
  );

  // Filter state driving the server-side list: each setter below mutates one
  // of these signals, which are combined into a single GetProductsQuery and
  // re-dispatched automatically (see constructor) — callers never build
  // GetProductsParams or call loadProducts themselves for filtering.
  private readonly _searchTerm = signal('');
  private readonly _categoryFilter = signal<string | null>(null);
  private readonly _supplierFilter = signal<string | null>(null);
  private readonly _stockStatusFilter = signal<StockStatus | null>(null);
  /** One card at a time: stagnant and a stock status never combine. */
  private readonly _stagnantFilter = signal(false);

  readonly searchTerm = this._searchTerm.asReadonly();
  readonly categoryFilter = this._categoryFilter.asReadonly();
  readonly supplierFilter = this._supplierFilter.asReadonly();
  readonly stockStatusFilter = this._stockStatusFilter.asReadonly();
  readonly stagnantFilter = this._stagnantFilter.asReadonly();

  private readonly structuredFilters = computed(() => ({
    categoryId: this._categoryFilter() ?? undefined,
    supplierId: this._supplierFilter() ?? undefined,
    stockStatus: this._stockStatusFilter() ?? undefined,
    stagnant: this._stagnantFilter() || undefined,
  }));

  /** The list query for the current filters, for an explicit first load. */
  readonly listParams = computed<GetProductsParams>(() => ({
    ...this.structuredFilters(),
    search: this._searchTerm().trim() || undefined,
  }));

  // GET /api/products/summary only accepts categoryId/supplierId (no
  // stockStatus or search — see contracts/products-summary-api.md), so it
  // reacts to its own, narrower slice of the filter state.
  private readonly summaryFilters = computed<GetProductsSummaryParams>(() => ({
    categoryId: this._categoryFilter() ?? undefined,
    supplierId: this._supplierFilter() ?? undefined,
  }));

  constructor() {
    const structured$ = toObservable(this.structuredFilters);
    // Only the free-text search is debounced — it is the one signal that
    // changes on every keystroke; category/supplier/status flip once per
    // click and should refetch immediately.
    const search$ = toObservable(this._searchTerm).pipe(
      debounceTime(300),
      map(term => term.trim() || undefined),
    );

    combineLatest([structured$, search$])
      .pipe(
        // Skip the initial combination (default, filter-less state): the
        // first load is triggered explicitly by the page's ngOnInit instead,
        // so it isn't delayed by search$'s debounce on cold start.
        skip(1),
        takeUntilDestroyed(),
      )
      .subscribe(([filters, search]) =>
        this.loadProducts({ ...filters, search }),
      );

    toObservable(this.summaryFilters)
      .pipe(skip(1), takeUntilDestroyed())
      .subscribe(filters => this.loadProductsSummary(filters));

    // Every write that changes the catalog moves the counters (stock, value, status counts, stagnant —
    // which only counts active items). The summary effect switchMaps, so a burst of writes ends in one load.
    this.actions$
      .pipe(
        ofType(
          ProductActions.createProductSuccess,
          ProductActions.updateProductSuccess,
          ProductActions.deleteProductSuccess,
          ProductActions.enableProductSuccess,
          ProductActions.disableProductSuccess,
          ProductActions.removeProductVariantSuccess,
          ServiceActions.createServiceSuccess,
          ServiceActions.updateServiceSuccess,
        ),
        takeUntilDestroyed(),
      )
      .subscribe(() => this.loadProductsSummary(this.summaryFilters()));
  }

  setSearchTerm(term: string): void {
    this._searchTerm.set(term);
  }

  setCategoryFilter(categoryId: string | null): void {
    this._categoryFilter.set(categoryId);
  }

  setSupplierFilter(supplierId: string | null): void {
    this._supplierFilter.set(supplierId);
  }

  setStockStatusFilter(status: StockStatus | null): void {
    this._stagnantFilter.set(false);
    this._stockStatusFilter.set(
      this._stockStatusFilter() === status ? null : status,
    );
  }

  toggleStagnantFilter(): void {
    this.setStagnantFilter(!this._stagnantFilter());
  }

  setStagnantFilter(stagnant: boolean): void {
    if (stagnant) {
      this._stockStatusFilter.set(null);
    }
    this._stagnantFilter.set(stagnant);
  }

  /** (Re)starts the products list with these filters: first page. */
  loadProducts(params?: GetProductsParams): void {
    this.store.dispatch(ProductActions.loadProducts({ params }));
  }

  /** Next page of the products list; ignored while loading or when there is none. */
  loadMoreProducts(): void {
    this.store.dispatch(ProductActions.loadMoreProducts());
  }

  loadProductsSummary(params?: GetProductsSummaryParams): void {
    this.store.dispatch(ProductActions.loadProductsSummary({ params }));
  }

  loadProduct(id: string): void {
    this.store.dispatch(ProductActions.loadProduct({ id }));
  }

  createProduct(request: CreateProductRequest): void {
    this.store.dispatch(ProductActions.createProduct({ request }));
  }

  saveProductEdit(id: string, request: UpdateProductRequest): void {
    this.store.dispatch(ProductActions.saveProductEdit({ id, request }));
  }

  disableProduct(id: string): void {
    this.store.dispatch(ProductActions.disableProduct({ id }));
  }

  enableProduct(id: string): void {
    this.store.dispatch(ProductActions.enableProduct({ id }));
  }

  /** Hard delete; sales already made are not touched. */
  deleteProduct(id: string): void {
    this.store.dispatch(ProductActions.deleteProduct({ id }));
  }

  removeProductVariant(variantId: string): void {
    this.store.dispatch(ProductActions.removeProductVariant({ variantId }));
  }

  clearSelectedProduct(): void {
    this.store.dispatch(ProductActions.clearSelectedProduct());
  }

  setSelectedLabelProducts(products: ProductListItem[]): void {
    this.store.dispatch(ProductActions.setSelectedLabelProducts({ products }));
  }

  clearSelectedLabelProducts(): void {
    this.store.dispatch(ProductActions.clearSelectedLabelProducts());
  }

  /** Fetches the full products of the ticked rows for the label pages. */
  loadLabelProducts(): void {
    this.store.dispatch(ProductActions.loadLabelProducts());
  }

  setLabelQuantity(key: string, quantity: number): void {
    this.store.dispatch(ProductActions.setLabelQuantity({ key, quantity }));
  }

  setLabelOnlyInStock(onlyInStock: boolean): void {
    this.store.dispatch(ProductActions.setLabelOnlyInStock({ onlyInStock }));
  }

  /** Back to each line's default amount. */
  resetLabelQuantities(): void {
    this.store.dispatch(ProductActions.resetLabelQuantities());
  }
}
