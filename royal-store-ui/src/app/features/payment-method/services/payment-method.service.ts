import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import {
  PaymentMethod,
  SavePaymentMethodRequest,
} from '../interfaces/payment-method.interface';

@Injectable({
  providedIn: 'root',
})
export class PaymentMethodService {
  private http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/payments`;

  getAll(): Observable<PaymentMethod[]> {
    return this.http.get<PaymentMethod[]>(this.apiUrl);
  }

  create(request: SavePaymentMethodRequest): Observable<PaymentMethod> {
    return this.http.post<PaymentMethod>(this.apiUrl, request);
  }

  update(
    id: string,
    request: SavePaymentMethodRequest,
  ): Observable<PaymentMethod> {
    return this.http.put<PaymentMethod>(`${this.apiUrl}/${id}`, request);
  }

  activate(id: string): Observable<PaymentMethod> {
    return this.http.patch<PaymentMethod>(`${this.apiUrl}/${id}/activate`, {});
  }

  deactivate(id: string): Observable<PaymentMethod> {
    return this.http.patch<PaymentMethod>(
      `${this.apiUrl}/${id}/deactivate`,
      {},
    );
  }
}
