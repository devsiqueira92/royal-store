import { inject, Injectable } from '@angular/core';
import { Store } from '@ngrx/store';
import { SalesDashboardRequest } from '../interfaces/sales-dashboard.interface';
import { DashboardActions } from '../store/dashboard.actions';
import {
  selectError,
  selectIsLoading,
  selectSales,
  selectStagnantProducts,
  selectStagnantProductsError,
  selectStagnantProductsLoading,
  selectUpcomingExpenses,
  selectUpcomingExpensesError,
  selectUpcomingExpensesLoading,
} from '../store/dashboard.selectors';

@Injectable({ providedIn: 'root' })
export class DashboardFacade {
  private readonly store = inject(Store);

  readonly sales = this.store.selectSignal(selectSales);
  readonly isLoading = this.store.selectSignal(selectIsLoading);
  readonly error = this.store.selectSignal(selectError);

  readonly upcomingExpenses = this.store.selectSignal(selectUpcomingExpenses);
  readonly upcomingExpensesLoading = this.store.selectSignal(selectUpcomingExpensesLoading);
  readonly upcomingExpensesError = this.store.selectSignal(selectUpcomingExpensesError);

  readonly stagnantProducts = this.store.selectSignal(selectStagnantProducts);
  readonly stagnantProductsLoading = this.store.selectSignal(selectStagnantProductsLoading);
  readonly stagnantProductsError = this.store.selectSignal(selectStagnantProductsError);

  loadSales(request: SalesDashboardRequest): void {
    this.store.dispatch(DashboardActions.loadSalesDashboard({ request }));
  }

  loadUpcomingExpenses(): void {
    this.store.dispatch(DashboardActions.loadUpcomingExpenses());
  }

  loadStagnantProducts(): void {
    this.store.dispatch(DashboardActions.loadStagnantProducts());
  }
}
