export type OnboardingStepId = 'theme' | 'profile' | 'paymentMethods' | 'loyalty';

export interface OnboardingStep {
  readonly id: OnboardingStepId;
  /** Child route under `/onboarding`. */
  readonly path: string;
  readonly icon: string;
  /** `onboarding.steps.<id>` holds the short label shown in the progress bar. */
  readonly labelKey: string;
  /** Store-wide settings (payment methods, loyalty tiers) only admins may change. */
  readonly adminOnly: boolean;
}

export const ONBOARDING_STEPS: readonly OnboardingStep[] = [
  { id: 'theme', path: 'theme', icon: 'pi pi-palette', labelKey: 'onboarding.steps.theme', adminOnly: false },
  { id: 'profile', path: 'profile', icon: 'pi pi-id-card', labelKey: 'onboarding.steps.profile', adminOnly: false },
  {
    id: 'paymentMethods',
    path: 'payment-methods',
    icon: 'pi pi-credit-card',
    labelKey: 'onboarding.steps.paymentMethods',
    adminOnly: true,
  },
  { id: 'loyalty', path: 'loyalty', icon: 'pi pi-star', labelKey: 'onboarding.steps.loyalty', adminOnly: true },
];
