import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { Product } from '../interfaces/product.interface';
import { CreateProductRequest } from '../interfaces/create-product-request.interface';
import { UpdateProductRequest } from '../interfaces/update-product-request.interface';
import { GetProductsParams } from '../interfaces/get-products-params.interface';
import { STOCK_STATUS_API_VALUE } from '../interfaces/product.interface';
import { ProductListItem } from '../interfaces/product-list-item.interface';
import {
  CursorPage,
  CursorPageParams,
} from '@app/shared/interfaces/cursor-page.interface';
import { withCursorPageParams } from '@app/shared/utils/cursor-page-params.util';
import {
  GetProductsSummaryParams,
  ProductsSummary,
} from '../interfaces/products-summary.interface';

/** Same limit as the API (`SetDefaultPricesValidator.MaxProducts`). */
export const MAX_REPRICED_PRODUCTS = 500;

export interface ProductDefaultPrice {
  productId: string;
  salePrice: number;
}

@Injectable({
  providedIn: 'root',
})
export class ProductService {
  private http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/products`;

  create(request: CreateProductRequest): Observable<Product> {
    return this.http.post<Product>(this.apiUrl, request);
  }

  update(id: string, request: UpdateProductRequest): Observable<Product> {
    return this.http.put<Product>(`${this.apiUrl}/${id}`, request);
  }

  /**
   * Prices on the default list, all or none; the API recalculates the lists whose percentage is based on
   * it. At most `MAX_REPRICED_PRODUCTS` per call.
   */
  setDefaultPrices(prices: readonly ProductDefaultPrice[]): Observable<void> {
    return this.http.put<void>(`${this.apiUrl}/prices/default`, { prices });
  }

  // NOTE: getAll/getById/disable are kind-agnostic — they also serve Services
  // (see contracts/services-api.md), so ServiceService reuses this client
  // for reads and doesn't duplicate them.

  disable(id: string): Observable<void> {
    return this.http.patch<void>(`${this.apiUrl}/${id}/disable`, {});
  }

  enable(id: string): Observable<void> {
    return this.http.patch<void>(`${this.apiUrl}/${id}/enable`, {});
  }

  /** One page of the products list, alphabetical; `page` absent → first page. */
  getAll(
    params?: GetProductsParams,
    page?: CursorPageParams,
  ): Observable<CursorPage<ProductListItem>> {
    let httpParams = withCursorPageParams(new HttpParams(), page);
    if (params?.isActive !== undefined) {
      httpParams = httpParams.set('isActive', params.isActive);
    }
    if (params?.categoryId !== undefined) {
      httpParams = httpParams.set('categoryId', params.categoryId);
    }
    if (params?.stockStatus !== undefined) {
      httpParams = httpParams.set(
        'stockStatus',
        STOCK_STATUS_API_VALUE[params.stockStatus],
      );
    }
    if (params?.supplierId !== undefined) {
      httpParams = httpParams.set('supplierId', params.supplierId);
    }
    if (params?.search !== undefined) {
      httpParams = httpParams.set('search', params.search);
    }
    if (params?.stagnant) {
      httpParams = httpParams.set('stagnant', true);
    }

    return this.http.get<CursorPage<ProductListItem>>(this.apiUrl, {
      params: httpParams,
    });
  }

  /** Full products for a selection (label printing); the API takes at most 100 ids per call. */
  getByIds(ids: string[]): Observable<Product[]> {
    let httpParams = new HttpParams();
    for (const id of ids) {
      httpParams = httpParams.append('ids', id);
    }
    return this.http.get<Product[]>(`${this.apiUrl}/by-ids`, { params: httpParams });
  }

  getSummary(params?: GetProductsSummaryParams): Observable<ProductsSummary> {
    let httpParams = new HttpParams();
    if (params?.categoryId !== undefined) {
      httpParams = httpParams.set('categoryId', params.categoryId);
    }
    if (params?.supplierId !== undefined) {
      httpParams = httpParams.set('supplierId', params.supplierId);
    }

    return this.http.get<ProductsSummary>(`${this.apiUrl}/summary`, {
      params: httpParams,
    });
  }

  /** Hard delete: the product leaves the catalog for good; sales already made keep what was sold. */
  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${id}`);
  }

  getById(id: string): Observable<Product> {
    return this.http.get<Product>(`${this.apiUrl}/${id}`);
  }

  removeVariant(variantId: string): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/variants/${variantId}`);
  }
}
