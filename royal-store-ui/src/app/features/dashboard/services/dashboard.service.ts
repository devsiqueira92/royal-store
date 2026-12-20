import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { SalesDashboard, SalesDashboardRequest } from '../interfaces/sales-dashboard.interface';
import { PurchasesDashboard } from '../interfaces/purchases-dashboard.interface';
import {
  AtRiskCustomers,
  SetupChecklist,
  StagnantProducts,
  UpcomingExpenses,
} from '../interfaces/home.interface';

/** Month, comparison month and time zone, as the dashboard endpoints read them. */
function periodParams(request: SalesDashboardRequest): HttpParams {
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
  return params;
}

@Injectable({ providedIn: 'root' })
export class DashboardService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/dashboard`;

  getSales(request: SalesDashboardRequest): Observable<SalesDashboard> {
    return this.http.get<SalesDashboard>(`${this.apiUrl}/sales`, { params: periodParams(request) });
  }

  /** Received purchases of the month against the comparison month (074 phase 4). */
  getPurchases(request: SalesDashboardRequest): Observable<PurchasesDashboard> {
    return this.http.get<PurchasesDashboard>(`${this.apiUrl}/purchases`, { params: periodParams(request) });
  }

  /** Payables overdue or due within `days` (needs `ExpensesView`). */
  getUpcomingExpenses(days: number): Observable<UpcomingExpenses> {
    const params = new HttpParams().set('days', days);
    return this.http.get<UpcomingExpenses>(`${environment.apiUrl}/api/expenses/upcoming`, { params });
  }

  getSetupChecklist(): Observable<SetupChecklist> {
    return this.http.get<SetupChecklist>(`${this.apiUrl}/setup-checklist`);
  }

  /** Customers in the RFM "at risk" segment (needs `ReportsViewFinancials`). */
  getAtRiskCustomers(): Observable<AtRiskCustomers> {
    return this.http.get<AtRiskCustomers>(`${this.apiUrl}/at-risk-customers`);
  }

  /** Products with stock and no sale in the last `days`. */
  getStagnantProducts(days: number): Observable<StagnantProducts> {
    const params = new HttpParams().set('days', days);
    return this.http.get<StagnantProducts>(`${this.apiUrl}/stagnant-products`, { params });
  }
}
