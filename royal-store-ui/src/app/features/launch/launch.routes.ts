import { Routes } from '@angular/router';

export const LAUNCH_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./pages/launch-page/launch-page.component').then((m) => m.LaunchPageComponent),
  },
];
