import { createActionGroup, emptyProps, props } from '@ngrx/store';
import {
  AccountDeletionResponse,
  AccountPreferences,
  ActiveSession,
  BillingDetails,
  Invoice,
  SecurityEvent,
  UpdateProfileRequest,
  UserProfile,
} from '../interfaces/user-account.interface';

export const AccountActions = createActionGroup({
  source: 'Account',
  events: {
    'Load Profile': emptyProps(),
    'Load Profile Success': props<{ profile: UserProfile }>(),
    'Load Profile Failure': props<{ error: string }>(),
    'Update Profile': props<{ request: UpdateProfileRequest }>(),
    'Update Profile Success': props<{ profile: UserProfile }>(),
    'Update Profile Failure': props<{ error: string }>(),

    'Load Sessions': emptyProps(),
    'Load Sessions Success': props<{ sessions: ActiveSession[] }>(),
    'Load Sessions Failure': props<{ error: string }>(),
    'End Other Sessions': emptyProps(),
    'End Other Sessions Success': props<{ sessions: ActiveSession[] }>(),
    'End Other Sessions Failure': props<{ error: string }>(),
    'Load Activity': emptyProps(),
    'Load Activity Success': props<{ activity: SecurityEvent[] }>(),
    'Load Activity Failure': props<{ error: string }>(),

    'Load Billing Details': emptyProps(),
    'Load Billing Details Success': props<{ details: BillingDetails | null }>(),
    'Load Billing Details Failure': props<{ error: string }>(),
    'Save Billing Details': props<{ details: BillingDetails }>(),
    'Save Billing Details Success': props<{ details: BillingDetails }>(),
    'Save Billing Details Failure': props<{ error: string }>(),
    'Load Invoices': emptyProps(),
    'Load Invoices Success': props<{ invoices: Invoice[] }>(),
    'Load Invoices Failure': props<{ error: string }>(),

    'Load Preferences': emptyProps(),
    'Load Preferences Success': props<{ preferences: AccountPreferences | null }>(),
    'Load Preferences Failure': props<{ error: string }>(),
    'Save Preferences': props<{ preferences: AccountPreferences }>(),
    'Save Preferences Success': props<{ preferences: AccountPreferences }>(),
    'Save Preferences Failure': props<{ error: string }>(),

    'Request Deletion': props<{ password: string }>(),
    'Request Deletion Success': props<{ response: AccountDeletionResponse }>(),
    'Request Deletion Failure': props<{ error: string }>(),
  },
});
