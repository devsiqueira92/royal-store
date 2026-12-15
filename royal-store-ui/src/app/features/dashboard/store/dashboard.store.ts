import {
  loadAtRiskCustomers,
  loadSalesDashboard,
  loadSetupChecklist,
  loadStagnantProducts,
  loadUpcomingExpenses,
} from './dashboard.effects';

export const dashboardStore = {
  loadSalesDashboard,
  loadUpcomingExpenses,
  loadStagnantProducts,
  loadAtRiskCustomers,
  loadSetupChecklist,
};
