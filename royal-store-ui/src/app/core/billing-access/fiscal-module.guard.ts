import { inject } from '@angular/core';
import { CanMatchFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { BillingAccessService } from './billing-access.service';

/** Opens the fiscal screens only while the store has the fiscal module; otherwise the plan page, where it is contracted. */
export const fiscalModuleGuard: CanMatchFn = () => {
  const router = inject(Router);
  return inject(BillingAccessService)
    .canIssueFiscal()
    .pipe(map(allowed => allowed || router.parseUrl('/profile/billing')));
};
