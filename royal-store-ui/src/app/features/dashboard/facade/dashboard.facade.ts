import { inject, Injectable } from '@angular/core';
import { Store } from '@ngrx/store';
import { SalesDashboardRequest } from '../interfaces/sales-dashboard.interface';
import { DashboardActions } from '../store/dashboard.actions';
import {
  selectAtRiskCustomers,
  selectAtRiskCustomersError,
  selectAtRiskCustomersLoading,
  selectError,
  selectIsLoading,
  selectPurchases,
  selectPurchasesError,
  selectPurchasesLoading,
  selectSales,
  selectSetupChecklist,
  selectSetupChecklistError,
  selectSetupChecklistLoading,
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

  readonly purchases = this.store.selectSignal(selectPurchases);
  readonly purchasesLoading = this.store.selectSignal(selectPurchasesLoading);
  readonly purchasesError = this.store.selectSignal(selectPurchasesError);

  readonly upcomingExpenses = this.store.selectSignal(selectUpcomingExpenses);
  readonly upcomingExpensesLoading = this.store.selectSignal(selectUpcomingExpensesLoading);
  readonly upcomingExpensesError = this.store.selectSignal(selectUpcomingExpensesError);

  readonly stagnantProducts = this.store.selectSignal(selectStagnantProducts);
  readonly stagnantProductsLoading = this.store.selectSignal(selectStagnantProductsLoading);
  readonly stagnantProductsError = this.store.selectSignal(selectStagnantProductsError);

  readonly atRiskCustomers = this.store.selectSignal(selectAtRiskCustomers);
  readonly atRiskCustomersLoading = this.store.selectSignal(selectAtRiskCustomersLoading);
  readonly atRiskCustomersError = this.store.selectSignal(selectAtRiskCustomersError);

  readonly setupChecklist = this.store.selectSignal(selectSetupChecklist);
  readonly setupChecklistLoading = this.store.selectSignal(selectSetupChecklistLoading);
  readonly setupChecklistError = this.store.selectSignal(selectSetupChecklistError);

  loadSales(request: SalesDashboardRequest): void {
    this.store.dispatch(DashboardActions.loadSalesDashboard({ request }));
  }

  loadPurchases(request: SalesDashboardRequest): void {
    this.store.dispatch(DashboardActions.loadPurchasesDashboard({ request }));
  }

  loadUpcomingExpenses(): void {
    this.store.dispatch(DashboardActions.loadUpcomingExpenses());
  }

  loadStagnantProducts(): void {
    this.store.dispatch(DashboardActions.loadStagnantProducts());
  }

  loadAtRiskCustomers(): void {
    this.store.dispatch(DashboardActions.loadAtRiskCustomers());
  }

  loadSetupChecklist(): void {
    this.store.dispatch(DashboardActions.loadSetupChecklist());
  }
}
