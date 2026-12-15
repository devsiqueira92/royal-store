import {
  loadCustomers,
  loadCustomer,
  createCustomer,
  updateCustomer,
  deactivateCustomer,
  reactivateCustomer,
  loadCashbackHistory,
  loadCashbackBalance,
  loadPurchaseHistory,
  loadContactTerms,
  searchCustomers,
} from './customer.effects';

export const customerStore = {
  loadCustomers,
  loadCustomer,
  createCustomer,
  updateCustomer,
  deactivateCustomer,
  reactivateCustomer,
  loadCashbackHistory,
  loadCashbackBalance,
  loadPurchaseHistory,
  loadContactTerms,
  searchCustomers,
};
