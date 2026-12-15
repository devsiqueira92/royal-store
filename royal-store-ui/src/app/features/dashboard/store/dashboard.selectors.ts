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
  selectSetupChecklist,
  selectSetupChecklistLoading,
  selectSetupChecklistError,
} = dashboardFeature;
