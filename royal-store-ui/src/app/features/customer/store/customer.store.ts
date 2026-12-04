import {
  loadCustomers,
  loadCustomer,
  createCustomer,
  updateCustomer,
  deactivateCustomer,
  reactivateCustomer,
  loadCashbackHistory,
  loadCashbackBalance,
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
  loadContactTerms,
  searchCustomers,
};
