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
  selectIsSaving,
  selectSearchResults,
  selectIsSearching,
  selectError,
} = customerFeature;
