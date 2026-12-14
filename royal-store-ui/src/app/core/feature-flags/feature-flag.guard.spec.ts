import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { featureFlagGuard } from './feature-flag.guard';
import { FEATURE_FLAGS, FeatureFlags } from './feature-flags';

@Component({ template: '' })
class BlankComponent {}

describe('featureFlagGuard', () => {
  async function open(sellers: boolean): Promise<string> {
    const flags: FeatureFlags = {
      fiscal: false,
      sellers,
      accountSecurity: false,
      accountBilling: false,
      fileUploads: false,
    };
    TestBed.configureTestingModule({
      providers: [
        { provide: FEATURE_FLAGS, useValue: flags },
        provideRouter([
          { path: 'sellers', canMatch: [featureFlagGuard('sellers', '/products')], component: BlankComponent },
          { path: 'products', component: BlankComponent },
        ]),
      ],
    });
    const router = TestBed.inject(Router);
    await router.navigateByUrl('/sellers');
    return router.url;
  }

  it('opens the route when the flag is on', async () => {
    expect(await open(true)).toBe('/sellers');
  });

  it('redirects when the flag is off', async () => {
    expect(await open(false)).toBe('/products');
  });
});
