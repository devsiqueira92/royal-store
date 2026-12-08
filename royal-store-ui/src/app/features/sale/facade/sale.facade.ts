import { computed, inject, Injectable, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { combineLatest, debounceTime, map, Observable, skip } from 'rxjs';
import { Store } from '@ngrx/store';
import { Actions, ofType } from '@ngrx/effects';
import { RegisterSaleRequest } from '../interfaces/register-sale-request.interface';
import { GetSalesListParams } from '../interfaces/get-sales-list-params.interface';
import { FulfillmentMode } from '../interfaces/checkout.interface';
import { SaleActions } from '../store/sale.actions';
import {
  selectError,
  selectPosProductsList,
  selectSales,
  selectIsLoadingSales,
  selectIsLoadingMoreSales,
  selectSalesHasMore,
  selectSalesLoadMoreFailed,
  selectSaleDetails,
  selectIsLoadingSaleDetails,
  selectIsReissuingInvoice,
  selectSaleReceipt,
  selectIsLoadingSaleReceipt,
  selectIsRegisteringSale,
  selectLastRegisterSaleResult,
  selectPriceListOptions,
  selectIsLoadingPriceListOptions,
  selectCart,
  selectCartItems,
} from '../store/sale.selectors';
import { SaleLineItem } from '../interfaces/sale-line-item.interface';
import { DiscountMode } from '../interfaces/sale-totals.interface';
import { SalePricingItem } from '../interfaces/sale-price-list-option.interface';
import { GetPosProductsParams } from '../interfaces/get-pos-products-params.interface';
import { PosProduct } from '../interfaces/pos-product.interface';
import { singlePosMatch } from '../interfaces/pos-product-search.util';
import { SaleService } from '../services/sale.service';
import { MAX_PAGE_SIZE } from '@app/shared/interfaces/cursor-page.interface';

@Injectable({
  providedIn: 'root',
})
export class SaleFacade {
  private store = inject(Store);
  private readonly saleService = inject(SaleService);

  error$ = this.store.select(selectError);
  /** The POS catalog loaded so far, with its filters and paging state. */
  readonly posProductsList = this.store.selectSignal(selectPosProductsList);
  sales$ = this.store.select(selectSales);
  isLoadingSales$ = this.store.select(selectIsLoadingSales);
  isLoadingMoreSales$ = this.store.select(selectIsLoadingMoreSales);
  salesHasMore$ = this.store.select(selectSalesHasMore);
  salesLoadMoreFailed$ = this.store.select(selectSalesLoadMoreFailed);
  saleDetails$ = this.store.select(selectSaleDetails);
  isLoadingSaleDetails$ = this.store.select(selectIsLoadingSaleDetails);
  readonly isReissuingInvoice = this.store.selectSignal(selectIsReissuingInvoice);
  readonly invoiceReissued$ = inject(Actions).pipe(ofType(SaleActions.reissueInvoiceSuccess));
  saleReceipt$ = this.store.select(selectSaleReceipt);
  isLoadingSaleReceipt$ = this.store.select(selectIsLoadingSaleReceipt);
  isRegisteringSale$ = this.store.select(selectIsRegisteringSale);
  lastRegisterSaleResult$ = this.store.select(selectLastRegisterSaleResult);
  priceListOptions$ = this.store.select(selectPriceListOptions);
  isLoadingPriceListOptions$ = this.store.select(selectIsLoadingPriceListOptions);
  cart$ = this.store.select(selectCart);
  cartItems$ = this.store.select(selectCartItems);

  /** What is typed in the POS search; kept here so it survives a trip to checkout. */
  private readonly _searchTerm = signal('');
  readonly searchTerm = this._searchTerm.asReadonly();

  setSearchTerm(term: string): void {
    this._searchTerm.set(term);
  }

  // Sales history filters: seller/customer name are free text (debounced, like
  // posProducts' search above); date range and fulfillment mode change in one
  // discrete step each, so they refetch immediately — same split as ProductFacade.
  private readonly _sellerNameFilter = signal('');
  private readonly _customerNameFilter = signal('');
  private readonly _soldFromFilter = signal<Date | null>(null);
  private readonly _soldToFilter = signal<Date | null>(null);
  private readonly _fulfillmentModeFilter = signal<FulfillmentMode | null>(null);

  readonly sellerNameFilter = this._sellerNameFilter.asReadonly();
  readonly customerNameFilter = this._customerNameFilter.asReadonly();
  readonly soldFromFilter = this._soldFromFilter.asReadonly();
  readonly soldToFilter = this._soldToFilter.asReadonly();
  readonly fulfillmentModeFilter = this._fulfillmentModeFilter.asReadonly();

  private readonly structuredSalesFilters = computed(() => ({
    soldFrom: toIsoDate(this._soldFromFilter()),
    soldTo: toIsoDate(this._soldToFilter()),
    fulfillmentMode: this._fulfillmentModeFilter() ?? undefined,
  }));

  constructor() {
    const structured$ = toObservable(this.structuredSalesFilters);
    const sellerName$ = toObservable(this._sellerNameFilter).pipe(
      debounceTime(300),
      map(term => term.trim() || undefined),
    );
    const customerName$ = toObservable(this._customerNameFilter).pipe(
      debounceTime(300),
      map(term => term.trim() || undefined),
    );

    combineLatest([structured$, sellerName$, customerName$])
      .pipe(skip(1), takeUntilDestroyed())
      .subscribe(([structured, sellerName, customerName]) =>
        this.loadSales({ ...structured, sellerName, customerName }),
      );
  }

  setSellerNameFilter(sellerName: string): void {
    this._sellerNameFilter.set(sellerName);
  }

  setCustomerNameFilter(customerName: string): void {
    this._customerNameFilter.set(customerName);
  }

  setSoldFromFilter(soldFrom: Date | null): void {
    this._soldFromFilter.set(soldFrom);
  }

  setSoldToFilter(soldTo: Date | null): void {
    this._soldToFilter.set(soldTo);
  }

  setFulfillmentModeFilter(fulfillmentMode: FulfillmentMode | null): void {
    this._fulfillmentModeFilter.set(fulfillmentMode);
  }

  /** (Re)starts the POS catalog with these filters: first page. */
  loadPosProducts(params: GetPosProductsParams): void {
    this.store.dispatch(SaleActions.loadPosProducts({ params }));
  }

  /** Next page of the POS catalog; ignored while loading or when there is none. */
  loadMorePosProducts(): void {
    this.store.dispatch(SaleActions.loadMorePosProducts());
  }

  /**
   * Asks the API for the one product `search` points at, without touching the list on screen. Sold-out
   * products are looked up too, so scanning one can say so instead of finding nothing.
   */
  findPosProduct({ categoryId, inStockOnly, search = '' }: GetPosProductsParams): Observable<PosProduct | null> {
    return this.saleService
      .getProducts({ categoryId, search }, { pageSize: MAX_PAGE_SIZE })
      .pipe(
        map(
          ({ items, hasMore }) =>
            singlePosMatch(items, search, false) ??
            singlePosMatch(
              inStockOnly ? items.filter(({ soldOut }) => !soldOut) : items,
              search,
              !hasMore,
            ),
        ),
      );
  }

  /** (Re)starts the sales history with these filters: first page. */
  loadSales(params?: GetSalesListParams): void {
    this.store.dispatch(SaleActions.loadSales({ params }));
  }

  /** Next page of the sales history; ignored while loading or when there is none. */
  loadMoreSales(): void {
    this.store.dispatch(SaleActions.loadMoreSales());
  }

  loadSaleDetails(saleId: string): void {
    this.store.dispatch(SaleActions.loadSaleDetails({ saleId }));
  }

  reissueInvoice(saleId: string): void {
    this.store.dispatch(SaleActions.reissueInvoice({ saleId }));
  }

  clearSaleDetails(): void {
    this.store.dispatch(SaleActions.clearSaleDetails());
  }

  loadSaleReceipt(saleId: string): void {
    this.store.dispatch(SaleActions.loadSaleReceipt({ saleId }));
  }

  clearSaleReceipt(): void {
    this.store.dispatch(SaleActions.clearSaleReceipt());
  }

  registerSale(request: RegisterSaleRequest): void {
    this.store.dispatch(SaleActions.registerSale({ request }));
  }

  clearRegisterSaleResult(): void {
    this.store.dispatch(SaleActions.clearRegisterSaleResult());
  }

  loadPriceListOptions(items: SalePricingItem[]): void {
    this.store.dispatch(SaleActions.loadPriceListOptions({ items }));
  }

  setCartItems(items: SaleLineItem[]): void {
    this.store.dispatch(SaleActions.setCartItems({ items }));
  }

  setCartDiscount(value: number, mode: DiscountMode): void {
    this.store.dispatch(SaleActions.setCartDiscount({ value, mode }));
  }

  clearCart(): void {
    this.store.dispatch(SaleActions.clearCart());
  }

  clearPriceListOptions(): void {
    this.store.dispatch(SaleActions.clearPriceListOptions());
  }
}

// DateOnly on the API side (yyyy-MM-dd) — built from local date parts so the
// day doesn't shift across the UTC boundary like toISOString() would.
function toIsoDate(date: Date | null): string | undefined {
  if (!date) {
    return undefined;
  }

  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}
