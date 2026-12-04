import { Routes } from '@angular/router';
import { featureFlagGuard } from '@app/core/feature-flags/feature-flag.guard';
import { AccountComponent } from './account.component';
import { AccountProfileTabComponent } from '../../components/account-profile-tab/account-profile-tab.component';
import { AccountSecurityTabComponent } from '../../components/account-security-tab/account-security-tab.component';
import { AccountBillingTabComponent } from '../../components/account-billing-tab/account-billing-tab.component';
import { AccountPreferencesTabComponent } from '../../components/account-preferences-tab/account-preferences-tab.component';
import { AccountPrivacyTabComponent } from '../../components/account-privacy-tab/account-privacy-tab.component';

/** One child route per tab; each tab loads and saves its own slice. */
export const ACCOUNT_ROUTES: Routes = [
  {
    path: '',
    component: AccountComponent,
    children: [
      { path: '', redirectTo: 'profile', pathMatch: 'full' },
      {
        path: 'profile',
        component: AccountProfileTabComponent,
      },
      {
        path: 'security',
        canMatch: [featureFlagGuard('accountSecurity', '/profile')],
        component: AccountSecurityTabComponent,
      },
      {
        path: 'billing',
        canMatch: [featureFlagGuard('accountBilling', '/profile')],
        component: AccountBillingTabComponent,
      },
      {
        path: 'preferences',
        component: AccountPreferencesTabComponent,
      },
      {
        path: 'privacy',
        component: AccountPrivacyTabComponent,
      },
      { path: '**', redirectTo: 'profile' },
    ],
  },
];
