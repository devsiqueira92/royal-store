import { inject } from '@angular/core';
import { ActivatedRouteSnapshot, CanActivateFn, Router, UrlTree } from '@angular/router';
import { combineLatest, filter, map, Observable, of, switchMap, take } from 'rxjs';
import { AuthFacade } from '@app/core/auth/facade/auth.facade';
import { AccountFacade } from '@app/features/profile/facade/account.facade';
import { AccountPreferences } from '@app/features/profile/interfaces/user-account.interface';

export const ONBOARDING_URL = '/onboarding';
/** `/onboarding?replay=true` opens the setup even when it was finished (menu entry, for testing). */
export const ONBOARDING_REPLAY_PARAM = 'replay';

/**
 * Resolves the signed-in user's saved preferences: `null` when they never saved any (the API
 * answered 204), `undefined` when the load failed or nobody is signed in — the guards then let the
 * navigation through rather than trap the user in the setup flow.
 */
function savedPreferences(): Observable<AccountPreferences | null | undefined> {
  const authFacade = inject(AuthFacade);
  const accountFacade = inject(AccountFacade);

  return combineLatest([authFacade.isAuthChecked$, authFacade.isAuthenticated$]).pipe(
    filter(([isAuthChecked]) => isAuthChecked),
    take(1),
    switchMap(([, isAuthenticated]) => {
      if (!isAuthenticated) {
        return of(undefined);
      }

      // Usually already loading (fetched on sign-in); a no-op then.
      accountFacade.ensurePreferences();
      return accountFacade.preferencesLoad$.pipe(
        filter(({ status }) => status === 'loaded' || status === 'error'),
        take(1),
        map(({ status, preferences }) => (status === 'loaded' ? preferences : undefined)),
      );
    }),
  );
}

/** Authenticated shell: a user who never saved preferences goes through the initial setup first. */
export const onboardingGuard: CanActivateFn = (): Observable<boolean | UrlTree> => {
  const router = inject(Router);
  return savedPreferences().pipe(
    map(preferences => (preferences === null ? router.createUrlTree([ONBOARDING_URL]) : true)),
  );
};

/**
 * The setup flow itself: once preferences exist it is done, so go back to the app — unless it is
 * explicitly replayed (`?replay=true`); finishing a replay updates the preferences.
 */
export const onboardingPendingGuard: CanActivateFn = (
  route: ActivatedRouteSnapshot,
): Observable<boolean | UrlTree> | boolean => {
  if (route.queryParamMap.get(ONBOARDING_REPLAY_PARAM) === 'true') {
    return true;
  }

  const router = inject(Router);
  return savedPreferences().pipe(
    map(preferences => (preferences ? router.createUrlTree(['/']) : true)),
  );
};
