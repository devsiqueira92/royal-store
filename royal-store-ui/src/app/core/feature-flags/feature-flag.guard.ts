import { inject } from '@angular/core';
import { CanMatchFn, Router } from '@angular/router';
import { FEATURE_FLAGS, FeatureFlag } from './feature-flags';

/** Opens the route only while `flag` is on; otherwise goes to `redirectTo`, without loading its code. */
export const featureFlagGuard =
  (flag: FeatureFlag, redirectTo = '/'): CanMatchFn =>
  () =>
    inject(FEATURE_FLAGS)[flag] || inject(Router).parseUrl(redirectTo);
