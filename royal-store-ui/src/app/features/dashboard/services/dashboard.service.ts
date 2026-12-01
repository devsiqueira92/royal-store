import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { SalesDashboard, SalesDashboardRequest } from '../interfaces/sales-dashboard.interface';

@Injectable({ providedIn: 'root' })
export class DashboardService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/dashboard`;

  getSales(request: SalesDashboardRequest): Observable<SalesDashboard> {
    let params = new HttpParams();
    if (request.month) {
      params = params.set('month', request.month);
    }
    if (request.compareMonth) {
      params = params.set('compare-month', request.compareMonth);
    }
    if (request.timeZone) {
      params = params.set('time-zone', request.timeZone);
    }

    return this.http.get<SalesDashboard>(`${this.apiUrl}/sales`, { params });
  }
}
