import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { CursorPage, CursorPageParams } from '@app/shared/interfaces/cursor-page.interface';
import { withCursorPageParams } from '@app/shared/utils/cursor-page-params.util';
import { ProductVariant } from '../interfaces/product.interface';
import { ProductCostHistory, StockAdjustmentRequest, StockMovement } from '../interfaces/stock-movement.interface';

/** A product's stock history (074) and the manual stock adjustment. */
@Injectable({
  providedIn: 'root',
})
export class StockMovementService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/products`;

  getPage(productId: string, page?: CursorPageParams): Observable<CursorPage<StockMovement>> {
    const params = withCursorPageParams(new HttpParams(), page);
    return this.http.get<CursorPage<StockMovement>>(`${this.apiUrl}/${productId}/stock-movements`, { params });
  }

  /** The events that moved the product's average cost (074 phase 4). */
  getCostHistory(productId: string): Observable<ProductCostHistory> {
    return this.http.get<ProductCostHistory>(`${this.apiUrl}/${productId}/cost-history`);
  }

  adjust(productId: string, variantId: string, request: StockAdjustmentRequest): Observable<ProductVariant> {
    return this.http.post<ProductVariant>(
      `${this.apiUrl}/${productId}/variants/${variantId}/stock-adjustments`,
      request,
    );
  }
}
