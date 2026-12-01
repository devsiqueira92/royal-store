import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, convertToParamMap, provideRouter, Router, UrlTree } from '@angular/router';
import { provideMockStore, MockStore } from '@ngrx/store/testing';
import { provideMockActions } from '@ngrx/effects/testing';
import { firstValueFrom, isObservable, EMPTY, Observable } from 'rxjs';
import { initialAuthState } from '@app/core/auth/store/auth.reducer';
import { initialAccountState, AccountState } from '@app/features/profile/store/account.reducer';
import { defaultPreferences } from '@app/features/profile/utils/preferences-options.util';
import { onboardingGuard, onboardingPendingGuard } from './onboarding.guard';

type GuardResult = boolean | UrlTree;

describe('onboarding guards', () => {
  function setup(account: Partial<AccountState>, isAuthenticated = true) {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideMockActions(() => EMPTY),
        provideMockStore({
          initialState: {
            auth: { ...initialAuthState, isAuthChecked: true, isAuthenticated },
            account: { ...initialAccountState, ...account },
          },
        }),
      ],
    });
    return TestBed.inject(MockStore);
  }

  async function run(guard: typeof onboardingGuard, queryParams: Record<string, string> = {}): Promise<GuardResult> {
    const route = { queryParamMap: convertToParamMap(queryParams) } as ActivatedRouteSnapshot;
    const result = TestBed.runInInjectionContext(() => guard(route, {} as never));
    return isObservable(result)
      ? firstValueFrom(result as Observable<GuardResult>)
      : (result as GuardResult);
  }

  const loaded = (preferences: AccountState['preferences']): Partial<AccountState> => ({
    preferences,
    status: { ...initialAccountState.status, preferences: 'loaded' },
  });

  it('sends a user without saved preferences to the setup', async () => {
    setup(loaded(null));

    const result = await run(onboardingGuard);

    expect(TestBed.inject(Router).serializeUrl(result as UrlTree)).toBe('/onboarding');
  });

  it('lets a user with saved preferences into the app', async () => {
    setup(loaded(defaultPreferences()));

    expect(await run(onboardingGuard)).toBe(true);
  });

  it('never traps the user when preferences failed to load', async () => {
    setup({ status: { ...initialAccountState.status, preferences: 'error' } });

    expect(await run(onboardingGuard)).toBe(true);
  });

  it('sends a user who already finished the setup back to the app', async () => {
    setup(loaded(defaultPreferences()));

    const result = await run(onboardingPendingGuard);

    expect(TestBed.inject(Router).serializeUrl(result as UrlTree)).toBe('/');
  });

  it('replays the finished setup when asked to', async () => {
    setup(loaded(defaultPreferences()));

    expect(await run(onboardingPendingGuard, { replay: 'true' })).toBe(true);
  });

  it('opens the setup while preferences were never saved', async () => {
    setup(loaded(null));

    expect(await run(onboardingPendingGuard)).toBe(true);
  });
});
