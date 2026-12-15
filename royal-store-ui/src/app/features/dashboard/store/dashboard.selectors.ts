import { dashboardFeature } from './dashboard.reducer';

export const {
  selectSales,
  selectIsLoading,
  selectError,
  selectUpcomingExpenses,
  selectUpcomingExpensesLoading,
  selectUpcomingExpensesError,
  selectStagnantProducts,
  selectStagnantProductsLoading,
  selectStagnantProductsError,
  selectAtRiskCustomers,
  selectAtRiskCustomersLoading,
  selectAtRiskCustomersError,
  selectSetupChecklist,
  selectSetupChecklistLoading,
  selectSetupChecklistError,
} = dashboardFeature;
