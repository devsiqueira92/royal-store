import { computed, inject, Injectable, Signal } from '@angular/core';
import { Store } from '@ngrx/store';
import { Actions, ofType } from '@ngrx/effects';
import { map } from 'rxjs';
import {
  AccountPreferences,
  BillingDetails,
  UpdateProfileRequest,
} from '../interfaces/user-account.interface';
import { AccountActions } from '../store/account.actions';
import { DEFAULT_MAX_INSTALLMENTS } from '../utils/preferences-options.util';
import { AccountRequest, AccountSlice } from '../store/account.reducer';
import {
  selectActivity,
  selectBillingDetails,
  selectInvoices,
  selectIsPending,
  selectPreferences,
  selectPreferencesLoad,
  selectProfile,
  selectSessions,
  selectSliceSettled,
  selectSliceStatus,
} from '../store/account.selectors';

/** Signal-based entry point to the account store for the account page tabs. */
@Injectable({ providedIn: 'root' })
export class AccountFacade {
  private readonly store = inject(Store);
  private readonly actions$ = inject(Actions);

  readonly profile = this.store.selectSignal(selectProfile);
  readonly sessions = this.store.selectSignal(selectSessions);
  readonly activity = this.store.selectSignal(selectActivity);
  readonly billingDetails = this.store.selectSignal(selectBillingDetails);
  readonly invoices = this.store.selectSignal(selectInvoices);
  readonly preferences = this.store.selectSignal(selectPreferences);
  /** Whether the user works with loyalty: on until preferences say otherwise. */
  readonly useLoyalty = computed(() => this.preferences()?.useLoyalty ?? true);
  /** Most installments the checkout offers on credit: 12 until preferences say otherwise. */
  readonly maxInstallments = computed(
    () => this.preferences()?.maxInstallments ?? DEFAULT_MAX_INSTALLMENTS,
  );
  /** For guards: preferences plus their load status. */
  readonly preferencesLoad$ = this.store.select(selectPreferencesLoad);

  /** Emits once a personal data update has succeeded / failed on the API. */
  readonly profileSaved$ = this.actions$.pipe(ofType(AccountActions.updateProfileSuccess), map(() => undefined));
  readonly profileSaveFailed$ = this.actions$.pipe(ofType(AccountActions.updateProfileFailure), map(() => undefined));
  /** Emits once preferences were saved (created or updated). */
  readonly preferencesSaved$ = this.actions$.pipe(
    ofType(AccountActions.savePreferencesSuccess),
    map(({ preferences }) => preferences),
  );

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
