import { createSelector } from '@ngrx/store';
import { accountFeature, AccountRequest, AccountSlice } from './account.reducer';

export const {
  selectProfile,
  selectSessions,
  selectActivity,
  selectBillingDetails,
  selectInvoices,
  selectPreferences,
  selectStatus,
  selectPending,
  selectDeletion,
  selectError,
} = accountFeature;

export const selectSliceStatus = (slice: AccountSlice) =>
  createSelector(selectStatus, status => status[slice]);

/** True once the slice answered — successfully or not — so the tab can leave its skeleton. */
export const selectSliceSettled = (slice: AccountSlice) =>
  createSelector(selectStatus, status => status[slice] === 'loaded' || status[slice] === 'error');

/** Preferences with where their load stands: `loaded` + null = the user never saved any. */
export const selectPreferencesLoad = createSelector(selectStatus, selectPreferences, (status, preferences) => ({
  status: status.preferences,
  preferences,
}));

export const selectIsPending = (request: AccountRequest) =>
  createSelector(selectPending, pending => pending.includes(request));
