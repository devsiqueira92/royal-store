import { inject, Injectable } from '@angular/core';
import { Store } from '@ngrx/store';
import { SalesDashboardRequest } from '../interfaces/sales-dashboard.interface';
import { DashboardActions } from '../store/dashboard.actions';
import { selectError, selectIsLoading, selectSales } from '../store/dashboard.selectors';

@Injectable({ providedIn: 'root' })
export class DashboardFacade {
  private readonly store = inject(Store);

  readonly sales = this.store.selectSignal(selectSales);
  readonly isLoading = this.store.selectSignal(selectIsLoading);
  readonly error = this.store.selectSignal(selectError);

  loadSales(request: SalesDashboardRequest): void {
    this.store.dispatch(DashboardActions.loadSalesDashboard({ request }));
  }
}
