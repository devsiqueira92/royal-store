import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import {
  ReceivablePage,
  ReceivableQuery,
  ReceiveReceivableRequest,
} from '../interfaces/receivable.interface';

@Injectable({
  providedIn: 'root',
})
export class ReceivableService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/receivables`;

  getPage({ filter, search, page, pageSize }: ReceivableQuery): Observable<ReceivablePage> {
    let params = new HttpParams().set('status', filter).set('page', page).set('page-size', pageSize);
    if (search) {
      params = params.set('search', search);
    }
    return this.http.get<ReceivablePage>(this.apiUrl, { params });
  }

  receive(id: string, request: ReceiveReceivableRequest): Observable<void> {
    return this.http.post<void>(`${this.apiUrl}/${id}/receive`, request);
  }

  reverse(id: string): Observable<void> {
    return this.http.post<void>(`${this.apiUrl}/${id}/reverse`, {});
  }
}
