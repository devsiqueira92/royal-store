import { inject, Injectable, Signal } from '@angular/core';
import { Store } from '@ngrx/store';
import {
  AccountPreferences,
  BillingDetails,
  UpdateProfileRequest,
} from '../interfaces/user-account.interface';
import { AccountActions } from '../store/account.actions';
import { AccountRequest, AccountSlice } from '../store/account.reducer';
import {
  selectActivity,
  selectBillingDetails,
  selectInvoices,
  selectIsPending,
  selectPreferences,
  selectProfile,
  selectSessions,
  selectSliceSettled,
  selectSliceStatus,
} from '../store/account.selectors';

/** Signal-based entry point to the account store for the account page tabs. */
@Injectable({ providedIn: 'root' })
export class AccountFacade {
  private readonly store = inject(Store);

  readonly profile = this.store.selectSignal(selectProfile);
  readonly sessions = this.store.selectSignal(selectSessions);
  readonly activity = this.store.selectSignal(selectActivity);
  readonly billingDetails = this.store.selectSignal(selectBillingDetails);
  readonly invoices = this.store.selectSignal(selectInvoices);
  readonly preferences = this.store.selectSignal(selectPreferences);

  settled(slice: AccountSlice): Signal<boolean> {
    return this.store.selectSignal(selectSliceSettled(slice));
  }

  pending(request: AccountRequest): Signal<boolean> {
    return this.store.selectSignal(selectIsPending(request));
  }

  loadProfile(): void {
    this.store.dispatch(AccountActions.loadProfile());
  }

  updateProfile(request: UpdateProfileRequest): void {
    this.store.dispatch(AccountActions.updateProfile({ request }));
  }

  loadSecurity(): void {
    this.store.dispatch(AccountActions.loadSessions());
    this.store.dispatch(AccountActions.loadActivity());
  }

  endOtherSessions(): void {
    this.store.dispatch(AccountActions.endOtherSessions());
  }

  loadBilling(): void {
    this.store.dispatch(AccountActions.loadBillingDetails());
    this.store.dispatch(AccountActions.loadInvoices());
  }

  saveBillingDetails(details: BillingDetails): void {
    this.store.dispatch(AccountActions.saveBillingDetails({ details }));
  }

  private readonly preferencesStatus = this.store.selectSignal(selectSliceStatus('preferences'));

  /** Preferences load at sign-in; only refetch when that never happened or failed. */
  ensurePreferences(): void {
    const status = this.preferencesStatus();
    if (status === 'idle' || status === 'error') {
      this.store.dispatch(AccountActions.loadPreferences());
    }
  }

  savePreferences(preferences: AccountPreferences): void {
    this.store.dispatch(AccountActions.savePreferences({ preferences }));
  }

  requestDeletion(password: string): void {
    this.store.dispatch(AccountActions.requestDeletion({ password }));
  }
}
