import { inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { Store } from '@ngrx/store';
import { TranslateService } from '@ngx-translate/core';
import { catchError, EMPTY, exhaustMap, filter, map, of, switchMap, tap, withLatestFrom } from 'rxjs';
import { AuthActions } from '@app/core/auth/store/auth.actions';
import { ThemeService } from '@app/core/layout/services/theme.service';
import { NotificationService } from '@app/shared/services/notification.service';
import { ThemePreference } from '../interfaces/user-account.interface';
import { AccountService } from '../services/account.service';
import { AccountActions } from './account.actions';
import { selectPreferences } from './account.selectors';

const toError = (error: HttpErrorResponse): string => error.error?.message ?? 'error.unknowError';

/* ---------- Profile ---------- */

export const loadProfile = createEffect(
  (actions$ = inject(Actions), service = inject(AccountService)) =>
    actions$.pipe(
      ofType(AccountActions.loadProfile),
      switchMap(() =>
        service.getProfile().pipe(
          map(profile => AccountActions.loadProfileSuccess({ profile })),
          catchError(error => of(AccountActions.loadProfileFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

export const updateProfile = createEffect(
  (actions$ = inject(Actions), service = inject(AccountService)) =>
    actions$.pipe(
      ofType(AccountActions.updateProfile),
      exhaustMap(({ request }) =>
        service.updateProfile(request).pipe(
          map(profile => AccountActions.updateProfileSuccess({ profile })),
          catchError(error => of(AccountActions.updateProfileFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

/* ---------- Security ---------- */

export const loadSessions = createEffect(
  (actions$ = inject(Actions), service = inject(AccountService)) =>
    actions$.pipe(
      ofType(AccountActions.loadSessions),
      switchMap(() =>
        service.getSessions().pipe(
          map(sessions => AccountActions.loadSessionsSuccess({ sessions })),
          catchError(error => of(AccountActions.loadSessionsFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

export const endOtherSessions = createEffect(
  (actions$ = inject(Actions), service = inject(AccountService)) =>
    actions$.pipe(
      ofType(AccountActions.endOtherSessions),
      exhaustMap(() =>
        service.endOtherSessions().pipe(
          map(sessions => AccountActions.endOtherSessionsSuccess({ sessions })),
          catchError(error => of(AccountActions.endOtherSessionsFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

/** Ending sessions writes a new line to the activity log: fetch it. */
export const refreshActivityAfterSessionsEnded = createEffect(
  (actions$ = inject(Actions)) =>
    actions$.pipe(
      ofType(AccountActions.endOtherSessionsSuccess),
      map(() => AccountActions.loadActivity()),
    ),
  { functional: true },
);

export const loadActivity = createEffect(
  (actions$ = inject(Actions), service = inject(AccountService)) =>
    actions$.pipe(
      ofType(AccountActions.loadActivity),
      switchMap(() =>
        service.getActivity().pipe(
          map(activity => AccountActions.loadActivitySuccess({ activity })),
          catchError(error => of(AccountActions.loadActivityFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

/* ---------- Billing ---------- */

export const loadBillingDetails = createEffect(
  (actions$ = inject(Actions), service = inject(AccountService)) =>
    actions$.pipe(
      ofType(AccountActions.loadBillingDetails),
      switchMap(() =>
        service.getBillingDetails().pipe(
          map(details => AccountActions.loadBillingDetailsSuccess({ details })),
          catchError(error => of(AccountActions.loadBillingDetailsFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

export const saveBillingDetails = createEffect(
  (actions$ = inject(Actions), service = inject(AccountService)) =>
    actions$.pipe(
      ofType(AccountActions.saveBillingDetails),
      exhaustMap(({ details }) =>
        service.saveBillingDetails(details).pipe(
          map(saved => AccountActions.saveBillingDetailsSuccess({ details: saved })),
          catchError(error => of(AccountActions.saveBillingDetailsFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

export const loadInvoices = createEffect(
  (actions$ = inject(Actions), service = inject(AccountService)) =>
    actions$.pipe(
      ofType(AccountActions.loadInvoices),
      switchMap(() =>
        service.getInvoices().pipe(
          map(invoices => AccountActions.loadInvoicesSuccess({ invoices })),
          catchError(error => of(AccountActions.loadInvoicesFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

/* ---------- Preferences ---------- */

export const loadPreferences = createEffect(
  (actions$ = inject(Actions), service = inject(AccountService)) =>
    actions$.pipe(
      ofType(AccountActions.loadPreferences),
      switchMap(() =>
        service.getPreferences().pipe(
          map(preferences => AccountActions.loadPreferencesSuccess({ preferences })),
          catchError(error => of(AccountActions.loadPreferencesFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

/** First save creates (POST), later ones update (PUT) — decided by what the API returned on load. */
export const savePreferences = createEffect(
  (actions$ = inject(Actions), service = inject(AccountService), store = inject(Store)) =>
    actions$.pipe(
      ofType(AccountActions.savePreferences),
      withLatestFrom(store.select(selectPreferences)),
      exhaustMap(([{ preferences }, existing]) =>
        (existing ? service.updatePreferences(preferences) : service.createPreferences(preferences)).pipe(
          map(saved => AccountActions.savePreferencesSuccess({ preferences: saved })),
          catchError(error => of(AccountActions.savePreferencesFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

/**
 * Preferences are fetched as soon as the user is known — fresh login or restored session — so
 * theme and language apply from the first screen, not only after opening the preferences tab.
 */
export const loadPreferencesOnSignIn = createEffect(
  (actions$ = inject(Actions)) =>
    actions$.pipe(
      ofType(AuthActions.checkAuthProfileSuccess),
      map(() => AccountActions.loadPreferences()),
    ),
  { functional: true },
);

/**
 * Loaded or saved preferences take effect at once: theme, then language (so the save toast reads
 * in it). A user who never saved any (API answered 204) keeps the device's current theme/language.
 */
export const applyPreferences = createEffect(
  (
    actions$ = inject(Actions),
    themeService = inject(ThemeService),
    translate = inject(TranslateService),
    notification = inject(NotificationService),
  ) =>
    actions$.pipe(
      ofType(AccountActions.loadPreferencesSuccess, AccountActions.savePreferencesSuccess),
      switchMap(action => {
        const { preferences } = action;
        if (!preferences) {
          return EMPTY;
        }
        themeService.setDarkMode(isDark(preferences.theme));
        return translate.use(preferences.language).pipe(map(() => action));
      }),
      filter(action => action.type === AccountActions.savePreferencesSuccess.type),
      tap(() => toast(notification, translate, 'preferencesSaved')),
    ),
  { functional: true, dispatch: false },
);

/* ---------- Deletion ---------- */

export const requestDeletion = createEffect(
  (actions$ = inject(Actions), service = inject(AccountService)) =>
    actions$.pipe(
      ofType(AccountActions.requestDeletion),
      exhaustMap(({ password }) =>
        service.requestDeletion({ password }).pipe(
          map(response => AccountActions.requestDeletionSuccess({ response })),
          catchError(error => of(AccountActions.requestDeletionFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

/** The API already cleared the cookies and revoked the sessions: leave the app. */
export const signOutAfterDeletion = createEffect(
  (actions$ = inject(Actions)) =>
    actions$.pipe(
      ofType(AccountActions.requestDeletionSuccess),
      map(() => AuthActions.logout()),
    ),
  { functional: true },
);

/* ---------- Toasts ---------- */

export const notifySuccess = createEffect(
  (
    actions$ = inject(Actions),
    notification = inject(NotificationService),
    translate = inject(TranslateService),
  ) =>
    actions$.pipe(
      ofType(
        AccountActions.updateProfileSuccess,
        AccountActions.endOtherSessionsSuccess,
        AccountActions.saveBillingDetailsSuccess,
        AccountActions.requestDeletionSuccess,
      ),
      tap(action => {
        switch (action.type) {
          case AccountActions.updateProfileSuccess.type:
            return toast(notification, translate, 'profileSaved');
          case AccountActions.endOtherSessionsSuccess.type:
            return toast(notification, translate, 'sessionsEnded');
          case AccountActions.saveBillingDetailsSuccess.type:
            return toast(notification, translate, 'billingSaved');
          default:
            return toast(notification, translate, 'accountDeleted', 'warn');
        }
      }),
    ),
  { functional: true, dispatch: false },
);

function toast(
  notification: NotificationService,
  translate: TranslateService,
  key: string,
  severity: 'success' | 'warn' = 'success',
): void {
  notification[severity]({
    summary: translate.instant(`account.toasts.${key}.summary`),
    detail: translate.instant(`account.toasts.${key}.detail`),
  });
}

function isDark(theme: ThemePreference): boolean {
  return theme === 'system' ? window.matchMedia('(prefers-color-scheme: dark)').matches : theme === 'dark';
}
