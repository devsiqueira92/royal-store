import { createFeature, createReducer, on } from '@ngrx/store';
import { AuthActions } from '@app/core/auth/store/auth.actions';
import {
  AccountAction,
  AccountDeletionResponse,
  AccountPreferences,
  ActiveSession,
  BillingDetails,
  Invoice,
  SecurityEvent,
  UserProfile,
} from '../interfaces/user-account.interface';
import { AccountActions } from './account.actions';

/** Slices backed by `api/account/*`. Everything else on the page stays on the mock service. */
export type AccountSlice = 'profile' | 'sessions' | 'activity' | 'billingDetails' | 'invoices' | 'preferences';

/** `loaded` with a null value means "nothing saved yet" (204), not "not fetched". */
export type LoadStatus = 'idle' | 'loading' | 'loaded' | 'error';

/** Mutations that go to the API. */
export type AccountRequest = Extract<
  AccountAction,
  'saveProfile' | 'endOtherSessions' | 'saveBilling' | 'savePreferences' | 'deleteAccount'
>;

export interface AccountState {
  profile: UserProfile | null;
  sessions: ActiveSession[];
  activity: SecurityEvent[];
  billingDetails: BillingDetails | null;
  invoices: Invoice[];
  preferences: AccountPreferences | null;
  status: Record<AccountSlice, LoadStatus>;
  pending: readonly AccountRequest[];
  deletion: AccountDeletionResponse | null;
  error: string | null;
}

export const initialAccountState: AccountState = {
  profile: null,
  sessions: [],
  activity: [],
  billingDetails: null,
  invoices: [],
  preferences: null,
  status: {
    profile: 'idle',
    sessions: 'idle',
    activity: 'idle',
    billingDetails: 'idle',
    invoices: 'idle',
    preferences: 'idle',
  },
  pending: [],
  deletion: null,
  error: null,
};

const withStatus = (state: AccountState, slice: AccountSlice, status: LoadStatus): AccountState['status'] => ({
  ...state.status,
  [slice]: status,
});

const start = (state: AccountState, request: AccountRequest): AccountState => ({
  ...state,
  pending: state.pending.includes(request) ? state.pending : [...state.pending, request],
  error: null,
});

const finish = (state: AccountState, request: AccountRequest, error: string | null = null): AccountState => ({
  ...state,
  pending: state.pending.filter(p => p !== request),
  error,
});

export const accountFeature = createFeature({
  name: 'account',
  reducer: createReducer(
    initialAccountState,

    // Profile
    on(AccountActions.loadProfile, (state): AccountState => ({
      ...state,
      status: withStatus(state, 'profile', 'loading'),
    })),
    on(AccountActions.loadProfileSuccess, (state, { profile }): AccountState => ({
      ...state,
      profile,
      status: withStatus(state, 'profile', 'loaded'),
    })),
    on(AccountActions.loadProfileFailure, (state, { error }): AccountState => ({
      ...state,
      error,
      status: withStatus(state, 'profile', 'error'),
    })),
    on(AccountActions.updateProfile, (state): AccountState => start(state, 'saveProfile')),
    on(AccountActions.updateProfileSuccess, (state, { profile }): AccountState => ({
      ...finish(state, 'saveProfile'),
      profile,
    })),
    on(AccountActions.updateProfileFailure, (state, { error }): AccountState => finish(state, 'saveProfile', error)),

    // Security
    on(AccountActions.loadSessions, (state): AccountState => ({
      ...state,
      status: withStatus(state, 'sessions', 'loading'),
    })),
    on(AccountActions.loadSessionsSuccess, (state, { sessions }): AccountState => ({
      ...state,
      sessions,
      status: withStatus(state, 'sessions', 'loaded'),
    })),
    on(AccountActions.loadSessionsFailure, (state, { error }): AccountState => ({
      ...state,
      error,
      status: withStatus(state, 'sessions', 'error'),
    })),
    on(AccountActions.endOtherSessions, (state): AccountState => start(state, 'endOtherSessions')),
    on(AccountActions.endOtherSessionsSuccess, (state, { sessions }): AccountState => ({
      ...finish(state, 'endOtherSessions'),
      sessions,
    })),
    on(AccountActions.endOtherSessionsFailure, (state, { error }): AccountState =>
      finish(state, 'endOtherSessions', error),
    ),
    on(AccountActions.loadActivity, (state): AccountState => ({
      ...state,
      status: withStatus(state, 'activity', 'loading'),
    })),
    on(AccountActions.loadActivitySuccess, (state, { activity }): AccountState => ({
      ...state,
      activity,
      status: withStatus(state, 'activity', 'loaded'),
    })),
    on(AccountActions.loadActivityFailure, (state, { error }): AccountState => ({
      ...state,
      error,
      status: withStatus(state, 'activity', 'error'),
    })),

    // Billing
    on(AccountActions.loadBillingDetails, (state): AccountState => ({
      ...state,
      status: withStatus(state, 'billingDetails', 'loading'),
    })),
    on(AccountActions.loadBillingDetailsSuccess, (state, { details }): AccountState => ({
      ...state,
      billingDetails: details,
      status: withStatus(state, 'billingDetails', 'loaded'),
    })),
    on(AccountActions.loadBillingDetailsFailure, (state, { error }): AccountState => ({
      ...state,
      error,
      status: withStatus(state, 'billingDetails', 'error'),
    })),
    on(AccountActions.saveBillingDetails, (state): AccountState => start(state, 'saveBilling')),
    on(AccountActions.saveBillingDetailsSuccess, (state, { details }): AccountState => ({
      ...finish(state, 'saveBilling'),
      billingDetails: details,
    })),
    on(AccountActions.saveBillingDetailsFailure, (state, { error }): AccountState =>
      finish(state, 'saveBilling', error),
    ),
    on(AccountActions.loadInvoices, (state): AccountState => ({
      ...state,
      status: withStatus(state, 'invoices', 'loading'),
    })),
    on(AccountActions.loadInvoicesSuccess, (state, { invoices }): AccountState => ({
      ...state,
      invoices,
      status: withStatus(state, 'invoices', 'loaded'),
    })),
    on(AccountActions.loadInvoicesFailure, (state, { error }): AccountState => ({
      ...state,
      error,
      status: withStatus(state, 'invoices', 'error'),
    })),

    // Preferences
    on(AccountActions.loadPreferences, (state): AccountState => ({
      ...state,
      status: withStatus(state, 'preferences', 'loading'),
    })),
    on(AccountActions.loadPreferencesSuccess, (state, { preferences }): AccountState => ({
      ...state,
      preferences,
      status: withStatus(state, 'preferences', 'loaded'),
    })),
    on(AccountActions.loadPreferencesFailure, (state, { error }): AccountState => ({
      ...state,
      error,
      status: withStatus(state, 'preferences', 'error'),
    })),
    on(AccountActions.savePreferences, (state): AccountState => start(state, 'savePreferences')),
    on(AccountActions.savePreferencesSuccess, (state, { preferences }): AccountState => ({
      ...finish(state, 'savePreferences'),
      preferences,
    })),
    on(AccountActions.savePreferencesFailure, (state, { error }): AccountState =>
      finish(state, 'savePreferences', error),
    ),

    // Deletion
    on(AccountActions.requestDeletion, (state): AccountState => start(state, 'deleteAccount')),
    on(AccountActions.requestDeletionSuccess, (state, { response }): AccountState => ({
      ...finish(state, 'deleteAccount'),
      deletion: response,
    })),
    on(AccountActions.requestDeletionFailure, (state, { error }): AccountState =>
      finish(state, 'deleteAccount', error),
    ),

    // The account belongs to whoever is signed in: never keep it past logout.
    on(AuthActions.logout, (): AccountState => initialAccountState),
  ),
});
