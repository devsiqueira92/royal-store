import { createActionGroup, props } from '@ngrx/store';
import { SalesDashboard, SalesDashboardRequest } from '../interfaces/sales-dashboard.interface';

export const DashboardActions = createActionGroup({
  source: 'Dashboard',
  events: {
    'Load Sales Dashboard': props<{ request: SalesDashboardRequest }>(),
    'Load Sales Dashboard Success': props<{ dashboard: SalesDashboard }>(),
    'Load Sales Dashboard Failure': props<{ error: string }>(),
  },
});
