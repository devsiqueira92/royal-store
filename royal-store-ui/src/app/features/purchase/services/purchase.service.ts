import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { CursorPage, CursorPageParams } from '@app/shared/interfaces/cursor-page.interface';
import { withCursorPageParams } from '@app/shared/utils/cursor-page-params.util';
import {
  PurchasableVariant,
  Purchase,
  PurchaseListItem,
  PurchaseRequest,
  PurchasesFilter,
  UpdatePurchaseRequest,
} from '../interfaces/purchase.interface';

/** How many matches the variant search shows. */
export const VARIANT_SEARCH_TAKE = 20;

@Injectable({
  providedIn: 'root',
})
export class PurchaseService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/purchases`;

  getPage(filter: PurchasesFilter | undefined, page?: CursorPageParams): Observable<CursorPage<PurchaseListItem>> {
    let params = withCursorPageParams(new HttpParams(), page);
    if (filter?.status) {
      params = params.set('status', filter.status);
    }
    if (filter?.supplierId) {
      params = params.set('supplier-id', filter.supplierId);
    }
    if (filter?.from) {
      params = params.set('from', filter.from);
    }
    if (filter?.to) {
      params = params.set('to', filter.to);
    }
    return this.http.get<CursorPage<PurchaseListItem>>(this.apiUrl, { params });
  }

  getById(id: string): Observable<Purchase> {
    return this.http.get<Purchase>(`${this.apiUrl}/${id}`);
  }

  create(request: PurchaseRequest): Observable<Purchase> {
    return this.http.post<Purchase>(this.apiUrl, request);
  }

  update(request: UpdatePurchaseRequest): Observable<Purchase> {
    return this.http.put<Purchase>(`${this.apiUrl}/${request.id}`, request);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${id}`);
  }

  receive(id: string, version: number): Observable<Purchase> {
    return this.http.patch<Purchase>(`${this.apiUrl}/${id}/receive`, { version });
  }

  cancel(id: string, version: number): Observable<Purchase> {
    return this.http.patch<Purchase>(`${this.apiUrl}/${id}/cancel`, { version });
  }

  searchVariants(search: string): Observable<PurchasableVariant[]> {
    let params = new HttpParams().set('take', VARIANT_SEARCH_TAKE);
    if (search) {
      params = params.set('search', search);
    }
    return this.http.get<PurchasableVariant[]>(`${this.apiUrl}/variants`, { params });
  }
}
