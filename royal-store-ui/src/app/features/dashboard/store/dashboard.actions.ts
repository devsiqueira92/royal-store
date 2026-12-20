import { createActionGroup, emptyProps, props } from '@ngrx/store';
import { SalesDashboard, SalesDashboardRequest } from '../interfaces/sales-dashboard.interface';
import { PurchasesDashboard } from '../interfaces/purchases-dashboard.interface';
import {
  AtRiskCustomers,
  SetupChecklist,
  StagnantProducts,
  UpcomingExpenses,
} from '../interfaces/home.interface';

export const DashboardActions = createActionGroup({
  source: 'Dashboard',
  events: {
    'Load Sales Dashboard': props<{ request: SalesDashboardRequest }>(),
    'Load Sales Dashboard Success': props<{ dashboard: SalesDashboard }>(),
    'Load Sales Dashboard Failure': props<{ error: string }>(),

    'Load Purchases Dashboard': props<{ request: SalesDashboardRequest }>(),
    'Load Purchases Dashboard Success': props<{ dashboard: PurchasesDashboard }>(),
    'Load Purchases Dashboard Failure': props<{ error: string }>(),

    'Load Upcoming Expenses': emptyProps(),
    'Load Upcoming Expenses Success': props<{ upcoming: UpcomingExpenses }>(),
    'Load Upcoming Expenses Failure': props<{ error: string }>(),

    'Load Stagnant Products': emptyProps(),
    'Load Stagnant Products Success': props<{ stagnant: StagnantProducts }>(),
    'Load Stagnant Products Failure': props<{ error: string }>(),

    'Load At Risk Customers': emptyProps(),
    'Load At Risk Customers Success': props<{ atRisk: AtRiskCustomers }>(),
    'Load At Risk Customers Failure': props<{ error: string }>(),

    'Load Setup Checklist': emptyProps(),
    'Load Setup Checklist Success': props<{ checklist: SetupChecklist }>(),
    'Load Setup Checklist Failure': props<{ error: string }>(),
  },
});
