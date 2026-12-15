import { inject, Injectable } from '@angular/core';
import { Store } from '@ngrx/store';
import { Actions, ofType } from '@ngrx/effects';
import { map } from 'rxjs';
import { CreateCustomerRequest } from '../interfaces/create-customer-request.interface';
import { UpdateCustomerRequest } from '../interfaces/update-customer-request.interface';
import { CustomerActions } from '../store/customer.actions';
import {
  selectCustomers,
  selectSelectedCustomer,
  selectCashbackHistory,
  selectCashbackBalance,
  selectContactTerms,
  selectIsLoading,
  selectIsLoadingHistory,
  selectIsLoadingBalance,
  selectCustomerRfm,
  selectRfmScores,
  selectRecentPurchaseRows,
  selectIsLoadingPurchases,
  selectCustomerSegment,
  selectIsSaving,
  selectSearchResults,
  selectIsSearching,
  selectError,
} from '../store/customer.selectors';

@Injectable({
  providedIn: 'root',
})
export class CustomerFacade {
  private store = inject(Store);
  private readonly actions$ = inject(Actions);

  customers$ = this.store.select(selectCustomers);
  selectedCustomer$ = this.store.select(selectSelectedCustomer);
  cashbackHistory$ = this.store.select(selectCashbackHistory);
  cashbackBalance$ = this.store.select(selectCashbackBalance);
  /** Every published text, the current one last; call `loadContactTerms` first. */
  contactTerms$ = this.store.select(selectContactTerms);
  isLoading$ = this.store.select(selectIsLoading);
  isLoadingHistory$ = this.store.select(selectIsLoadingHistory);
  isLoadingBalance$ = this.store.select(selectIsLoadingBalance);
  /** RFM summary of the selected customer; null until `loadPurchaseHistory` answers. */
  customerRfm$ = this.store.select(selectCustomerRfm);
  rfmScores$ = this.store.select(selectRfmScores);
  /** Latest purchases, newest first, folded into list rows. */
  recentPurchases$ = this.store.select(selectRecentPurchaseRows);
  isLoadingPurchases$ = this.store.select(selectIsLoadingPurchases);
  /** RFM segment of the customer last loaded by `loadCustomerSegment`/`loadPurchaseHistory`. */
  customerSegment$ = this.store.select(selectCustomerSegment);
  isSaving$ = this.store.select(selectIsSaving);
  error$ = this.store.select(selectError);
  searchResults$ = this.store.select(selectSearchResults);
  isSearching$ = this.store.select(selectIsSearching);

  saved$ = this.actions$.pipe(
    ofType(
      CustomerActions.createCustomerSuccess,
      CustomerActions.updateCustomerSuccess,
    ),
    map(({ customer }) => customer),
  );

  /** Creations only — for screens that register a customer and then use it (checkout quick add). */
  created$ = this.actions$.pipe(
    ofType(CustomerActions.createCustomerSuccess),
    map(({ customer }) => customer),
  );

  loadCustomers(): void {
    this.store.dispatch(CustomerActions.loadCustomers());
  }

  loadCustomer(id: string): void {
    this.store.dispatch(CustomerActions.loadCustomer({ id }));
  }

  createCustomer(request: CreateCustomerRequest): void {
    this.store.dispatch(CustomerActions.createCustomer({ request }));
  }

  updateCustomer(id: string, request: UpdateCustomerRequest): void {
    this.store.dispatch(CustomerActions.updateCustomer({ id, request }));
  }

  deactivateCustomer(id: string): void {
    this.store.dispatch(CustomerActions.deactivateCustomer({ id }));
  }

  reactivateCustomer(id: string): void {
    this.store.dispatch(CustomerActions.reactivateCustomer({ id }));
  }

  loadCashbackHistory(id: string): void {
    this.store.dispatch(CustomerActions.loadCashbackHistory({ id }));
  }

  loadCashbackBalance(id: string): void {
    this.store.dispatch(CustomerActions.loadCashbackBalance({ id }));
  }

  /** RFM summary and latest purchases of a customer (customer details). */
  loadPurchaseHistory(id: string): void {
    this.store.dispatch(CustomerActions.loadPurchaseHistory({ id }));
  }

  /** RFM segment only, no purchase list (checkout picker). */
  loadCustomerSegment(id: string): void {
    this.store.dispatch(CustomerActions.loadPurchaseHistory({ id, take: 0 }));
  }

  clearPurchaseHistory(): void {
    this.store.dispatch(CustomerActions.clearPurchaseHistory());
  }

  loadContactTerms(): void {
    this.store.dispatch(CustomerActions.loadContactTerms());
  }

  clearCashbackBalance(): void {
    this.store.dispatch(CustomerActions.clearCashbackBalance());
  }

  /** Debounce before calling: each call is one request (the previous one is cancelled). */
  searchCustomers(search: string): void {
    this.store.dispatch(CustomerActions.searchCustomers({ search }));
  }

  clearCustomerSearch(): void {
    this.store.dispatch(CustomerActions.clearCustomerSearch());
  }

  clearSelectedCustomer(): void {
    this.store.dispatch(CustomerActions.clearSelectedCustomer());
  }
}
