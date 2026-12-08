import { createActionGroup, emptyProps, props } from '@ngrx/store';
import { PosProduct } from '../interfaces/pos-product.interface';
import { GetPosProductsParams } from '../interfaces/get-pos-products-params.interface';
import { RegisterSaleRequest } from '../interfaces/register-sale-request.interface';
import { RegisterSaleResponse } from '../interfaces/register-sale-response.interface';
import { GetSalesListParams } from '../interfaces/get-sales-list-params.interface';
import { SaleListItem } from '../interfaces/sale-list-item.interface';
import { SaleDetails } from '../interfaces/sale-details.interface';
import { SaleReceipt } from '../interfaces/sale-receipt.interface';
import { CursorPage } from '@app/shared/interfaces/cursor-page.interface';
import { SaleLineItem } from '../interfaces/sale-line-item.interface';
import { DiscountMode } from '../interfaces/sale-totals.interface';
import {
  SalePriceListOption,
  SalePricingItem,
} from '../interfaces/sale-price-list-option.interface';

export const SaleActions = createActionGroup({
  source: 'Sale',
  events: {
    /** (Re)starts the POS catalog with these filters: first page. */
    'Load Pos Products': props<{ params?: GetPosProductsParams }>(),
    /** Next page of the POS catalog (infinite scroll). */
    'Load More Pos Products': emptyProps(),
    'Load Pos Products Success': props<{ page: CursorPage<PosProduct>; append: boolean }>(),
    'Load Pos Products Failure': props<{ error: string; append: boolean }>(),
    /** (Re)starts the list with these filters: first page. */
    'Load Sales': props<{ params?: GetSalesListParams }>(),
    /** Next page of the current list (infinite scroll). */
    'Load More Sales': emptyProps(),
    'Load Sales Success': props<{ page: CursorPage<SaleListItem>; append: boolean }>(),
    'Load Sales Failure': props<{ error: string; append: boolean }>(),
    'Load Sale Details': props<{ saleId: string }>(),
    'Load Sale Details Success': props<{ saleDetails: SaleDetails }>(),
    'Load Sale Details Failure': props<{ error: string }>(),
    'Clear Sale Details': emptyProps(),
    /** Issues a rejected NFC-e again with the products' current fiscal data. */
    'Reissue Invoice': props<{ saleId: string }>(),
    'Reissue Invoice Success': props<{ saleId: string }>(),
    'Reissue Invoice Failure': props<{ error: string }>(),
    'Load Sale Receipt': props<{ saleId: string }>(),
    'Load Sale Receipt Success': props<{ saleReceipt: SaleReceipt }>(),
    'Load Sale Receipt Failure': props<{ error: string }>(),
    'Clear Sale Receipt': emptyProps(),
    'Register Sale': props<{ request: RegisterSaleRequest }>(),
    'Register Sale Success': props<{ response: RegisterSaleResponse }>(),
    'Register Sale Failure': props<{ error: string }>(),
    'Clear Register Sale Result': emptyProps(),
    'Load Price List Options': props<{ items: SalePricingItem[] }>(),
    'Load Price List Options Success': props<{ options: SalePriceListOption[] }>(),
    'Load Price List Options Failure': props<{ error: string }>(),
    'Clear Price List Options': emptyProps(),
    'Set Cart Items': props<{ items: SaleLineItem[] }>(),
    'Set Cart Discount': props<{ value: number; mode: DiscountMode }>(),
    'Clear Cart': emptyProps(),
  },
});
