import { customerFeature } from './customer.reducer';

export const {
  selectCustomers,
  selectSelectedCustomer,
  selectCashbackHistory,
  selectCashbackBalance,
  selectContactTerms,
  selectIsLoading,
  selectIsLoadingHistory,
  selectIsLoadingBalance,
  selectSearchResults,
  selectIsSearching,
  selectError,
} = customerFeature;
