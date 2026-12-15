import { createFeature, createReducer, on } from '@ngrx/store';
import { Customer } from '../interfaces/customer.interface';
import { CashbackEntry } from '../interfaces/cashback-entry.interface';
import { ContactTerms } from '../interfaces/contact-consent.interface';
import { CustomerSearchItem } from '../interfaces/customer-search-item.interface';
import { CustomerPurchaseHistory } from '../interfaces/customer-purchase.interface';
import { CustomerActions } from './customer.actions';

export interface CustomerState {
  customers: Customer[];
  selectedCustomer: Customer | null;
  cashbackHistory: CashbackEntry[];
  cashbackBalance: number | null;
  isLoading: boolean;
  isLoadingHistory: boolean;
  isLoadingBalance: boolean;
  /** RFM summary and latest sales of the selected customer; null until loaded. */
  purchaseHistory: CustomerPurchaseHistory | null;
  isLoadingPurchases: boolean;
  /** A create or an update is on its way to the API (drives the form's submit spinner). */
  isSaving: boolean;
  /** The published texts a customer accepts to be phoned, the current one last. */
  contactTerms: ContactTerms[];
  /** Results of the checkout customer search (at most 5). */
  searchResults: CustomerSearchItem[];
  isSearching: boolean;
  error: string | null;
}

export const initialCustomerState: CustomerState = {
  customers: [],
  selectedCustomer: null,
  cashbackHistory: [],
  cashbackBalance: null,
  isLoading: false,
  isLoadingHistory: false,
  isLoadingBalance: false,
  purchaseHistory: null,
  isLoadingPurchases: false,
  isSaving: false,
  contactTerms: [],
  searchResults: [],
  isSearching: false,
  error: null,
};

const setActive = (
  state: CustomerState,
  id: string,
  isActive: boolean,
): CustomerState => ({
  ...state,
  customers: state.customers.map(c => (c.id === id ? { ...c, isActive } : c)),
  selectedCustomer:
    state.selectedCustomer?.id === id
      ? { ...state.selectedCustomer, isActive }
      : state.selectedCustomer,
  isLoading: false,
});

export const customerFeature = createFeature({
  name: 'customer',
  reducer: createReducer(
    initialCustomerState,
    on(
      CustomerActions.loadCustomers,
      CustomerActions.loadCustomer,
      CustomerActions.deactivateCustomer,
      CustomerActions.reactivateCustomer,
      (state): CustomerState => ({ ...state, isLoading: true, error: null }),
    ),
    on(
      CustomerActions.createCustomer,
      CustomerActions.updateCustomer,
      (state): CustomerState => ({
        ...state,
        isLoading: true,
        isSaving: true,
        error: null,
      }),
    ),
    on(
      CustomerActions.loadCustomersFailure,
      CustomerActions.loadCustomerFailure,
      CustomerActions.deactivateCustomerFailure,
      CustomerActions.reactivateCustomerFailure,
      (state, { error }): CustomerState => ({
        ...state,
        isLoading: false,
        error,
      }),
    ),
    on(
      CustomerActions.createCustomerFailure,
      CustomerActions.updateCustomerFailure,
      (state, { error }): CustomerState => ({
        ...state,
        isLoading: false,
        isSaving: false,
        error,
      }),
    ),
    on(
      CustomerActions.loadCustomersSuccess,
      (state, { customers }): CustomerState => ({
        ...state,
        customers,
        isLoading: false,
      }),
    ),
    on(
      CustomerActions.loadCustomerSuccess,
      (state, { customer }): CustomerState => ({
        ...state,
        selectedCustomer: customer,
        isLoading: false,
      }),
    ),
    on(
      CustomerActions.createCustomerSuccess,
      (state, { customer }): CustomerState => ({
        ...state,
        customers: [...state.customers, customer],
        isLoading: false,
        isSaving: false,
      }),
    ),
    on(
      CustomerActions.updateCustomerSuccess,
      (state, { customer }): CustomerState => ({
        ...state,
        customers: state.customers.map(c =>
          c.id === customer.id ? customer : c,
        ),
        selectedCustomer:
          state.selectedCustomer?.id === customer.id
            ? customer
            : state.selectedCustomer,
        isLoading: false,
        isSaving: false,
      }),
    ),
    on(CustomerActions.deactivateCustomerSuccess, (state, { id }) =>
      setActive(state, id, false),
    ),
    on(CustomerActions.reactivateCustomerSuccess, (state, { id }) =>
      setActive(state, id, true),
    ),
    on(CustomerActions.loadCashbackHistory, (state): CustomerState => ({
      ...state,
      cashbackHistory: [],
      isLoadingHistory: true,
    })),
    on(
      CustomerActions.loadCashbackHistorySuccess,
      (state, { entries }): CustomerState => ({
        ...state,
        cashbackHistory: entries,
        isLoadingHistory: false,
      }),
    ),
    on(
      CustomerActions.loadCashbackHistoryFailure,
      (state, { error }): CustomerState => ({
        ...state,
        isLoadingHistory: false,
        error,
      }),
    ),
    on(CustomerActions.loadCashbackBalance, (state): CustomerState => ({
      ...state,
      cashbackBalance: null,
      isLoadingBalance: true,
    })),
    on(
      CustomerActions.loadCashbackBalanceSuccess,
      (state, { balance }): CustomerState => ({
        ...state,
        cashbackBalance: balance,
        isLoadingBalance: false,
      }),
    ),
    on(
      CustomerActions.loadCashbackBalanceFailure,
      (state, { error }): CustomerState => ({
        ...state,
        cashbackBalance: null,
        isLoadingBalance: false,
        error,
      }),
    ),
    on(CustomerActions.clearCashbackBalance, (state): CustomerState => ({
      ...state,
      cashbackBalance: null,
      isLoadingBalance: false,
    })),
    on(CustomerActions.loadPurchaseHistory, (state): CustomerState => ({
      ...state,
      purchaseHistory: null,
      isLoadingPurchases: true,
    })),
    on(
      CustomerActions.loadPurchaseHistorySuccess,
      (state, { history }): CustomerState => ({
        ...state,
        purchaseHistory: history,
        isLoadingPurchases: false,
      }),
    ),
    on(
      CustomerActions.loadPurchaseHistoryFailure,
      (state, { error }): CustomerState => ({
        ...state,
        isLoadingPurchases: false,
        error,
      }),
    ),
    on(CustomerActions.clearPurchaseHistory, (state): CustomerState => ({
      ...state,
      purchaseHistory: null,
      isLoadingPurchases: false,
    })),
    on(
      CustomerActions.loadContactTermsSuccess,
      (state, { contactTerms }): CustomerState => ({ ...state, contactTerms }),
    ),
    on(
      CustomerActions.loadContactTermsFailure,
      (state, { error }): CustomerState => ({ ...state, error }),
    ),
    on(CustomerActions.searchCustomers, (state): CustomerState => ({
      ...state,
      isSearching: true,
    })),
    on(
      CustomerActions.searchCustomersSuccess,
      (state, { customers }): CustomerState => ({
        ...state,
        searchResults: customers,
        isSearching: false,
      }),
    ),
    // Not written to `error`: a failed lookup just shows no results, it is not a screen error.
    on(CustomerActions.searchCustomersFailure, (state): CustomerState => ({
      ...state,
      searchResults: [],
      isSearching: false,
    })),
    on(CustomerActions.clearCustomerSearch, (state): CustomerState => ({
      ...state,
      searchResults: [],
      isSearching: false,
    })),
    on(CustomerActions.clearSelectedCustomer, (state): CustomerState => ({
      ...state,
      selectedCustomer: null,
      cashbackHistory: [],
      cashbackBalance: null,
      purchaseHistory: null,
      isLoadingPurchases: false,
    })),
  ),
});
