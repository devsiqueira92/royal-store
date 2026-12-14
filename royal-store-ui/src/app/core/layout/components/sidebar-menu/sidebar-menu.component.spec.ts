import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { provideTranslateService } from '@ngx-translate/core';
import { MockStore, provideMockStore } from '@ngrx/store/testing';
import { provideMockActions } from '@ngrx/effects/testing';
import { EMPTY } from 'rxjs';
import { FEATURE_FLAGS } from '@app/core/feature-flags/feature-flags';
import { defaultPreferences } from '@app/features/profile/utils/preferences-options.util';
import { initialAccountState } from '@app/features/profile/store/account.reducer';

import { routes as appRoutes } from '../../../../app.routes';
import { SidebarMenuComponent } from './sidebar-menu.component';

describe('SidebarMenuComponent', () => {
  let component: SidebarMenuComponent;
  let fixture: ComponentFixture<SidebarMenuComponent>;
  const flags = { fiscal: false, sellers: true, accountSecurity: false, accountBilling: false, fileUploads: false };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SidebarMenuComponent],
      // The nav renders translated labels behind router links.
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideTranslateService({}),
        provideMockStore({ initialState: { account: initialAccountState } }),
        provideMockActions(() => EMPTY),
        { provide: FEATURE_FLAGS, useValue: flags },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(SidebarMenuComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('only links to routes that exist in the app', () => {
    const links = fixture.nativeElement.querySelectorAll('a[href]');
    const hrefs = Array.from(links).map(link => (link as HTMLAnchorElement).getAttribute('href') ?? '');

    // Top-level paths of the authenticated shell (`/configuration` once sat in the menu with no route).
    // Top-level routes too: the initial setup lives outside the shell.
    const shell = appRoutes.find(route => route.path === '' && route.children);
    const knownPaths = new Set(
      [...(shell?.children ?? []), ...appRoutes].map(route => route.path).filter(Boolean),
    );

    expect(hrefs.length).toBeGreaterThan(0);
    for (const href of hrefs) {
      expect(knownPaths, href).toContain(href.split('?')[0].split('/')[1]);
    }
    expect(hrefs).toContain('/dashboard');
  });

  it('hides the loyalty entry when the user turned loyalty off', () => {
    const hrefs = () =>
      Array.from(fixture.nativeElement.querySelectorAll('a[href]')).map(link =>
        (link as HTMLAnchorElement).getAttribute('href'),
      );
    expect(hrefs()).toContain('/loyalty');

    TestBed.inject(MockStore).setState({
      account: { ...initialAccountState, preferences: { ...defaultPreferences(), useLoyalty: false } },
    });
    fixture.detectChanges();

    expect(hrefs()).not.toContain('/loyalty');
    expect(hrefs()).toContain('/customers');
  });

  it('shows a flagged entry only while its flag is on', () => {
    expect(fixture.nativeElement.querySelector('a[href="/sellers"]')).not.toBeNull();
    expect(fixture.nativeElement.querySelector('a[href="/ibs-cbs-rules"]')).toBeNull();
  });
});
