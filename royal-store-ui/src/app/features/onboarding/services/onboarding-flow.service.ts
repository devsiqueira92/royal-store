import { computed, DestroyRef, inject, Injectable, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { ThemeService } from '@app/core/layout/services/theme.service';
import { AccountFacade } from '@app/features/profile/facade/account.facade';
import { LanguagePreference } from '@app/features/profile/interfaces/user-account.interface';
import {
  DEFAULT_MAX_INSTALLMENTS,
  defaultPreferences,
  defaultTimeZone,
} from '@app/features/profile/utils/preferences-options.util';
import { ONBOARDING_URL } from '../guards/onboarding.guard';
import { ONBOARDING_STEPS, OnboardingStep, OnboardingStepId } from '../interfaces/onboarding-step.interface';

export type OnboardingTheme = 'light' | 'dark';

/**
 * State and navigation of the initial setup. Provided on the `/onboarding` route, so the choices
 * live while the user walks the steps and are dropped once the flow is left.
 *
 * Personal data, payment methods and loyalty tiers are saved by their own steps as the user goes;
 * theme, the installments limit and the loyalty choice are kept here and saved together, as the
 * user's preferences, by the last step — that save is what marks the setup as done. Language and
 * time zone are not asked: the current language and the browser's zone are saved.
 */
@Injectable()
export class OnboardingFlowService {
  private readonly accountFacade = inject(AccountFacade);
  private readonly themeService = inject(ThemeService);
  private readonly translate = inject(TranslateService);
  private readonly router = inject(Router);

  readonly isAdmin = computed(() => this.accountFacade.profile()?.role === 'admin');
  readonly steps = computed<readonly OnboardingStep[]>(() =>
    ONBOARDING_STEPS.filter(step => !step.adminOnly || this.isAdmin()),
  );

  readonly theme = signal<OnboardingTheme>(this.themeService.isDarkMode() ? 'dark' : 'light');
  private readonly language: LanguagePreference = this.translate.getCurrentLang() === 'en' ? 'en' : 'pt';
  /** A replayed setup starts from the saved preferences; a first one from the defaults. */
  private readonly saved = this.accountFacade.preferences();

  private readonly timeZone = this.saved?.timeZone ?? defaultTimeZone();
  /** Loyalty is opt-in: its tiers start inactive, so the program starts off too. */
  readonly useLoyalty = signal(this.saved?.useLoyalty ?? false);
  readonly maxInstallments = signal(this.saved?.maxInstallments ?? DEFAULT_MAX_INSTALLMENTS);

  readonly finishing = this.accountFacade.pending('savePreferences');

  constructor() {
    this.accountFacade.preferencesSaved$
      .pipe(takeUntilDestroyed(inject(DestroyRef)))
      .subscribe(() => this.router.navigateByUrl('/'));
  }

  indexOf(id: OnboardingStepId): number {
    return this.steps().findIndex(step => step.id === id);
  }

  isFirst(id: OnboardingStepId): boolean {
    return this.indexOf(id) === 0;
  }

  isLast(id: OnboardingStepId): boolean {
    return this.indexOf(id) === this.steps().length - 1;
  }

  setTheme(theme: OnboardingTheme): void {
    this.theme.set(theme);
  }

  /** The app follows the chosen theme from here on, before the preferences are even saved. */
  applyTheme(): void {
    this.themeService.setDarkMode(this.theme() === 'dark');
  }

  next(current: OnboardingStepId): void {
    if (this.isLast(current)) {
      this.finish();
      return;
    }
    this.goTo(this.steps()[this.indexOf(current) + 1]);
  }

  back(current: OnboardingStepId): void {
    const index = this.indexOf(current);
    if (index > 0) {
      this.goTo(this.steps()[index - 1]);
    }
  }

  /** Saves the preferences; `preferencesSaved$` then takes the user into the app. */
  private finish(): void {
    this.accountFacade.savePreferences({
      // A replay keeps the notification settings already saved.
      ...(this.saved ?? defaultPreferences()),
      theme: this.theme(),
      language: this.language,
      timeZone: this.timeZone,
      // Only admins see the payments and loyalty steps; everyone else keeps what they had.
      useLoyalty: this.isAdmin() ? this.useLoyalty() : (this.saved?.useLoyalty ?? true),
      maxInstallments: this.maxInstallments(),
    });
  }

  private goTo(step: OnboardingStep): void {
    this.router.navigate([ONBOARDING_URL, step.path]);
  }
}
