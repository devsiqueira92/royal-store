import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { PosProduct } from '../interfaces/pos-product.interface';
import { GetPosProductsParams } from '../interfaces/get-pos-products-params.interface';
import { RegisterSaleRequest } from '../interfaces/register-sale-request.interface';
import { RegisterSaleResponse } from '../interfaces/register-sale-response.interface';
import { SaleListItem } from '../interfaces/sale-list-item.interface';
import { GetSalesListParams } from '../interfaces/get-sales-list-params.interface';
import { SaleDetails } from '../interfaces/sale-details.interface';
import { SaleReceipt } from '../interfaces/sale-receipt.interface';
import {
  SalePriceListOption,
  SalePricingItem,
} from '../interfaces/sale-price-list-option.interface';
import {
  CursorPage,
  CursorPageParams,
} from '@app/shared/interfaces/cursor-page.interface';
import { withCursorPageParams } from '@app/shared/utils/cursor-page-params.util';

@Injectable({
  providedIn: 'root',
})
export class SaleService {
  private http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/sales`;

  registerSale(request: RegisterSaleRequest): Observable<RegisterSaleResponse> {
    return this.http.post<RegisterSaleResponse>(this.apiUrl, request);
  }

  /** One page of the variants the POS can sell, by name; `page` absent → first page. */
  getProducts(
    filters?: GetPosProductsParams,
    page?: CursorPageParams,
  ): Observable<CursorPage<PosProduct>> {
    let params = withCursorPageParams(new HttpParams(), page);
    if (filters?.categoryId) {
      params = params.set('category-id', filters.categoryId);
    }
    if (filters?.inStockOnly) {
      params = params.set('in-stock', true);
    }
    if (filters?.search) {
      params = params.set('search', filters.search);
    }

    return this.http.get<CursorPage<PosProduct>>(`${this.apiUrl}/products`, { params });
  }

  /** Active price lists, default first, each with the cart priced on it. */
  getPriceListOptions(
    items: SalePricingItem[],
  ): Observable<SalePriceListOption[]> {
    return this.http.post<SalePriceListOption[]>(
      `${this.apiUrl}/price-list-options`,
      { items },
    );
  }

  /** One page of the store's sales, newest first (067); `page` absent → first page. */
  getAll(
    params?: GetSalesListParams,
    page?: CursorPageParams,
  ): Observable<CursorPage<SaleListItem>> {
    let httpParams = withCursorPageParams(new HttpParams(), page);
    if (params?.sellerName) {
      httpParams = httpParams.set('seller-name', params.sellerName);
    }
    if (params?.customerName) {
      httpParams = httpParams.set('customer-name', params.customerName);
    }
    if (params?.soldFrom) {
      httpParams = httpParams.set('sold-from', params.soldFrom);
    }
    if (params?.soldTo) {
      httpParams = httpParams.set('sold-to', params.soldTo);
    }
    if (params?.fulfillmentMode) {
      httpParams = httpParams.set('fulfillment-mode', params.fulfillmentMode);
    }

    return this.http.get<CursorPage<SaleListItem>>(this.apiUrl, {
      params: httpParams,
    });
  }

  getById(id: string): Observable<SaleDetails> {
    return this.http.get<SaleDetails>(`${this.apiUrl}/${id}`);
  }

  reissueInvoice(id: string): Observable<void> {
    return this.http.post<void>(`${this.apiUrl}/${id}/invoice/reissue`, null);
  }

  getReceipt(id: string): Observable<SaleReceipt> {
    return this.http.get<SaleReceipt>(`${this.apiUrl}/${id}/receipt`);
  }
}
