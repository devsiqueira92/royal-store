import { createFeature, createReducer, on } from '@ngrx/store';
import { AuthActions } from '@app/core/auth/store/auth.actions';
import { SalesDashboard } from '../interfaces/sales-dashboard.interface';
import { SetupChecklist, StagnantProducts, UpcomingExpenses } from '../interfaces/home.interface';
import { DashboardActions } from './dashboard.actions';

export interface DashboardState {
  sales: SalesDashboard | null;
  isLoading: boolean;
  error: string | null;
  upcomingExpenses: UpcomingExpenses | null;
  upcomingExpensesLoading: boolean;
  upcomingExpensesError: string | null;
  stagnantProducts: StagnantProducts | null;
  stagnantProductsLoading: boolean;
  stagnantProductsError: string | null;
  setupChecklist: SetupChecklist | null;
  setupChecklistLoading: boolean;
  setupChecklistError: string | null;
}

const initialState: DashboardState = {
  sales: null,
  isLoading: false,
  error: null,
  upcomingExpenses: null,
  upcomingExpensesLoading: false,
  upcomingExpensesError: null,
  stagnantProducts: null,
  stagnantProductsLoading: false,
  stagnantProductsError: null,
  setupChecklist: null,
  setupChecklistLoading: false,
  setupChecklistError: null,
};

export const dashboardFeature = createFeature({
  name: 'dashboard',
  reducer: createReducer(
    initialState,
    // The previous figures stay on screen while the next month loads (no flash to skeleton).
    on(DashboardActions.loadSalesDashboard, (state): DashboardState => ({
      ...state,
      isLoading: true,
      error: null,
    })),
    on(DashboardActions.loadSalesDashboardSuccess, (state, { dashboard }): DashboardState => ({
      ...state,
      sales: dashboard,
      isLoading: false,
    })),
    on(DashboardActions.loadSalesDashboardFailure, (state, { error }): DashboardState => ({
      ...state,
      isLoading: false,
      error,
    })),
    on(DashboardActions.loadUpcomingExpenses, (state): DashboardState => ({
      ...state,
      upcomingExpensesLoading: true,
      upcomingExpensesError: null,
    })),
    on(DashboardActions.loadUpcomingExpensesSuccess, (state, { upcoming }): DashboardState => ({
      ...state,
      upcomingExpenses: upcoming,
      upcomingExpensesLoading: false,
    })),
    on(DashboardActions.loadUpcomingExpensesFailure, (state, { error }): DashboardState => ({
      ...state,
      upcomingExpensesLoading: false,
      upcomingExpensesError: error,
    })),
    on(DashboardActions.loadStagnantProducts, (state): DashboardState => ({
      ...state,
      stagnantProductsLoading: true,
      stagnantProductsError: null,
    })),
    on(DashboardActions.loadStagnantProductsSuccess, (state, { stagnant }): DashboardState => ({
      ...state,
      stagnantProducts: stagnant,
      stagnantProductsLoading: false,
    })),
    on(DashboardActions.loadStagnantProductsFailure, (state, { error }): DashboardState => ({
      ...state,
      stagnantProductsLoading: false,
      stagnantProductsError: error,
    })),
    on(DashboardActions.loadSetupChecklist, (state): DashboardState => ({
      ...state,
      setupChecklistLoading: true,
      setupChecklistError: null,
    })),
    on(DashboardActions.loadSetupChecklistSuccess, (state, { checklist }): DashboardState => ({
      ...state,
      setupChecklist: checklist,
      setupChecklistLoading: false,
    })),
    on(DashboardActions.loadSetupChecklistFailure, (state, { error }): DashboardState => ({
      ...state,
      setupChecklistLoading: false,
      setupChecklistError: error,
    })),
    on(AuthActions.logout, (): DashboardState => initialState),
  ),
});
