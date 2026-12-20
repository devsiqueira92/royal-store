import {
  loadAtRiskCustomers,
  loadPurchasesDashboard,
  loadSalesDashboard,
  loadSetupChecklist,
  loadStagnantProducts,
  loadUpcomingExpenses,
} from './dashboard.effects';

export const dashboardStore = {
  loadSalesDashboard,
  loadPurchasesDashboard,
  loadUpcomingExpenses,
  loadStagnantProducts,
  loadAtRiskCustomers,
  loadSetupChecklist,
};
