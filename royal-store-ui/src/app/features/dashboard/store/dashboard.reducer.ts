import { createFeature, createReducer, on } from '@ngrx/store';
import { AuthActions } from '@app/core/auth/store/auth.actions';
import { SalesDashboard } from '../interfaces/sales-dashboard.interface';
import { DashboardActions } from './dashboard.actions';

export interface DashboardState {
  sales: SalesDashboard | null;
  isLoading: boolean;
  error: string | null;
}

const initialState: DashboardState = {
  sales: null,
  isLoading: false,
  error: null,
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
    on(AuthActions.logout, (): DashboardState => initialState),
  ),
});
