import { Routes } from '@angular/router';
import { OnboardingLayoutComponent } from './components/onboarding-layout/onboarding-layout.component';
import { OnboardingFlowService } from './services/onboarding-flow.service';

/** `/onboarding/*` — the initial setup, one child route per step (see `ONBOARDING_STEPS`). */
export const ONBOARDING_ROUTES: Routes = [
  {
    path: '',
    component: OnboardingLayoutComponent,
    // One flow per visit: the choices live while the steps are walked.
    providers: [OnboardingFlowService],
    children: [
      { path: '', redirectTo: 'theme', pathMatch: 'full' },
      {
        path: 'theme',
        loadComponent: () =>
          import('./pages/onboarding-theme/onboarding-theme.component').then(m => m.OnboardingThemeComponent),
      },
      {
        path: 'profile',
        loadComponent: () =>
          import('./pages/onboarding-profile/onboarding-profile.component').then(m => m.OnboardingProfileComponent),
      },
      {
        path: 'store',
        loadComponent: () =>
          import('./pages/onboarding-store/onboarding-store.component').then(m => m.OnboardingStoreComponent),
      },
      {
        path: 'payment-methods',
        loadComponent: () =>
          import('./pages/onboarding-payment-methods/onboarding-payment-methods.component').then(
            m => m.OnboardingPaymentMethodsComponent,
          ),
      },
      {
        path: 'loyalty',
        loadComponent: () =>
          import('./pages/onboarding-loyalty/onboarding-loyalty.component').then(m => m.OnboardingLoyaltyComponent),
      },
      { path: '**', redirectTo: 'theme' },
    ],
  },
];
