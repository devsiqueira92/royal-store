import { Routes } from '@angular/router';
import { ProfileComponent } from './pages/profile/profile.component';

export const PROFILE_ROUTES: Routes = [
  // { path: '', component: ProfileComponent },
  // Mock-backed account management, for layout validation before the API exists.
  {
    path: '',
    loadChildren: () => import('./pages/account/account.routes').then(m => m.ACCOUNT_ROUTES),
  },
];
