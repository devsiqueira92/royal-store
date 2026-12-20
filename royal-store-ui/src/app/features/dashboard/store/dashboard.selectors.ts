import { dashboardFeature } from './dashboard.reducer';

export const {
  selectSales,
  selectIsLoading,
  selectError,
  selectPurchases,
  selectPurchasesLoading,
  selectPurchasesError,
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
