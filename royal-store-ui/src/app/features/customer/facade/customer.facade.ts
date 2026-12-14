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
