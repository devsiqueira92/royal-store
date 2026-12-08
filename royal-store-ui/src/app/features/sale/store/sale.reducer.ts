import { createFeature, createReducer, on } from '@ngrx/store';
import { PosProduct } from '../interfaces/pos-product.interface';
import { GetPosProductsParams } from '../interfaces/get-pos-products-params.interface';
import { RegisterSaleResponse } from '../interfaces/register-sale-response.interface';
import { SaleListItem } from '../interfaces/sale-list-item.interface';
import { SaleDetails } from '../interfaces/sale-details.interface';
import { SaleReceipt } from '../interfaces/sale-receipt.interface';
import { GetSalesListParams } from '../interfaces/get-sales-list-params.interface';
import {
  initialPagedListState,
  pagedList,
  PagedListState,
} from '@app/shared/utils/paged-list-state.util';
import { SalePriceListOption } from '../interfaces/sale-price-list-option.interface';
import { EMPTY_SALE_CART, SaleCart } from '../interfaces/sale-cart.interface';
import { SaleActions } from './sale.actions';

export interface SaleState {
  /** POS catalog, cursor-paged for infinite scroll (067). */
  posProductsList: PagedListState<PosProduct, GetPosProductsParams>;
  /** Sales history, cursor-paged for infinite scroll (067). */
  salesList: PagedListState<SaleListItem, GetSalesListParams>;
  saleDetails: SaleDetails | null;
  isLoadingSaleDetails: boolean;
  isReissuingInvoice: boolean;
  saleReceipt: SaleReceipt | null;
  isLoadingSaleReceipt: boolean;
  isRegisteringSale: boolean;
  lastRegisterSaleResult: RegisterSaleResponse | null;
  /** Price lists offered at checkout, each with the current cart priced on it. */
  priceListOptions: SalePriceListOption[];
  isLoadingPriceListOptions: boolean;
  /** The sale being built at the POS, shared by the cart and the checkout page. */
  cart: SaleCart;
  error: string | null;
}

export const initialSaleState: SaleState = {
  posProductsList: initialPagedListState<PosProduct, GetPosProductsParams>(),
  salesList: initialPagedListState<SaleListItem, GetSalesListParams>(),
  saleDetails: null,
  isLoadingSaleDetails: false,
  isReissuingInvoice: false,
  saleReceipt: null,
  isLoadingSaleReceipt: false,
  isRegisteringSale: false,
  lastRegisterSaleResult: null,
  priceListOptions: [],
  isLoadingPriceListOptions: false,
  cart: EMPTY_SALE_CART,
  error: null,
};

export const saleFeature = createFeature({
  name: 'sale',
  reducer: createReducer(
    initialSaleState,
    on(SaleActions.loadPosProducts, (state, { params }): SaleState => ({
      ...state,
      posProductsList: pagedList.firstPageRequested(state.posProductsList, params),
      error: null,
    })),
    on(SaleActions.loadMorePosProducts, (state): SaleState => ({
      ...state,
      posProductsList: pagedList.nextPageRequested(state.posProductsList),
    })),
    on(SaleActions.loadPosProductsSuccess, (state, { page, append }): SaleState => ({
      ...state,
      posProductsList: pagedList.pageLoaded(state.posProductsList, page, append),
    })),
    on(SaleActions.loadPosProductsFailure, (state, { error, append }): SaleState => ({
      ...state,
      posProductsList: pagedList.pageFailed(state.posProductsList, append),
      error,
    })),
    on(SaleActions.loadSales, (state, { params }): SaleState => ({
      ...state,
      salesList: pagedList.firstPageRequested(state.salesList, params),
      error: null,
    })),
    on(SaleActions.loadMoreSales, (state): SaleState => ({
      ...state,
      salesList: pagedList.nextPageRequested(state.salesList),
    })),
    on(SaleActions.loadSalesSuccess, (state, { page, append }): SaleState => ({
      ...state,
      salesList: pagedList.pageLoaded(state.salesList, page, append),
    })),
    on(SaleActions.loadSalesFailure, (state, { error, append }): SaleState => ({
      ...state,
      salesList: pagedList.pageFailed(state.salesList, append),
      error,
    })),
    on(SaleActions.loadSaleDetails, (state, { saleId }): SaleState => ({
      ...state,
      saleDetails: state.saleDetails?.id === saleId ? state.saleDetails : null,
      isLoadingSaleDetails: true,
      error: null,
    })),
    on(SaleActions.loadSaleDetailsSuccess, (state, { saleDetails }): SaleState => ({
      ...state,
      saleDetails,
      isLoadingSaleDetails: false,
    })),
    on(SaleActions.loadSaleDetailsFailure, (state, { error }): SaleState => ({
      ...state,
      isLoadingSaleDetails: false,
      error,
    })),
    on(SaleActions.reissueInvoice, (state): SaleState => ({ ...state, isReissuingInvoice: true })),
    // Back in the queue: shown as pending until the worker is done and the details are loaded again.
    on(SaleActions.reissueInvoiceSuccess, (state, { saleId }): SaleState => ({
      ...state,
      isReissuingInvoice: false,
      saleDetails:
        state.saleDetails?.id === saleId
          ? {
              ...state.saleDetails,
              invoice: { status: 'Pending', accessKey: null, danfeUrl: null, errorMessage: null },
            }
          : state.saleDetails,
    })),
    on(SaleActions.reissueInvoiceFailure, (state): SaleState => ({ ...state, isReissuingInvoice: false })),
    on(SaleActions.clearSaleDetails, (state): SaleState => ({
      ...state,
      saleDetails: null,
    })),
    on(SaleActions.loadSaleReceipt, (state): SaleState => ({
      ...state,
      saleReceipt: null,
      isLoadingSaleReceipt: true,
      error: null,
    })),
    on(SaleActions.loadSaleReceiptSuccess, (state, { saleReceipt }): SaleState => ({
      ...state,
      saleReceipt,
      isLoadingSaleReceipt: false,
    })),
    on(SaleActions.loadSaleReceiptFailure, (state, { error }): SaleState => ({
      ...state,
      isLoadingSaleReceipt: false,
      error,
    })),
    on(SaleActions.clearSaleReceipt, (state): SaleState => ({
      ...state,
      saleReceipt: null,
    })),
    on(SaleActions.registerSale, (state): SaleState => ({
      ...state,
      isRegisteringSale: true,
      error: null,
    })),
    on(SaleActions.registerSaleSuccess, (state, { response }): SaleState => ({
      ...state,
      isRegisteringSale: false,
      lastRegisterSaleResult: response,
      // The cart is now a registered sale: the next one starts empty.
      cart: EMPTY_SALE_CART,
    })),
    on(SaleActions.registerSaleFailure, (state, { error }): SaleState => ({
      ...state,
      isRegisteringSale: false,
      error,
    })),
    on(SaleActions.clearRegisterSaleResult, (state): SaleState => ({
      ...state,
      lastRegisterSaleResult: null,
    })),
    on(SaleActions.loadPriceListOptions, (state): SaleState => ({
      ...state,
      priceListOptions: [],
      isLoadingPriceListOptions: true,
    })),
    on(SaleActions.loadPriceListOptionsSuccess, (state, { options }): SaleState => ({
      ...state,
      priceListOptions: options,
      isLoadingPriceListOptions: false,
    })),
    // Not written to `error`: the checkout dialog reads that one as a failed registration.
    on(SaleActions.loadPriceListOptionsFailure, (state): SaleState => ({
      ...state,
      isLoadingPriceListOptions: false,
    })),
    on(SaleActions.setCartItems, (state, { items }): SaleState => ({
      ...state,
      cart: { ...state.cart, items },
    })),
    on(SaleActions.setCartDiscount, (state, { value, mode }): SaleState => ({
      ...state,
      cart: { ...state.cart, discountValue: value, discountMode: mode },
    })),
    on(SaleActions.clearCart, (state): SaleState => ({
      ...state,
      cart: EMPTY_SALE_CART,
    })),
    on(SaleActions.clearPriceListOptions, (state): SaleState => ({
      ...state,
      priceListOptions: [],
      isLoadingPriceListOptions: false,
    })),
  ),
});
