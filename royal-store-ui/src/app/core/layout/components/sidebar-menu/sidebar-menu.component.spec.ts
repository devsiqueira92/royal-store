import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { provideTranslateService } from '@ngx-translate/core';

import { routes as appRoutes } from '../../../../app.routes';
import { SidebarMenuComponent } from './sidebar-menu.component';

describe('SidebarMenuComponent', () => {
  let component: SidebarMenuComponent;
  let fixture: ComponentFixture<SidebarMenuComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SidebarMenuComponent],
      // The nav renders translated labels behind router links.
      providers: [provideRouter([]), provideHttpClient(), provideTranslateService({})],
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
    const shell = appRoutes.find(route => route.path === '' && route.children);
    const knownPaths = new Set((shell?.children ?? []).map(route => route.path).filter(Boolean));

    expect(hrefs.length).toBeGreaterThan(0);
    for (const href of hrefs) {
      expect(knownPaths, href).toContain(href.split('/')[1]);
    }
    expect(hrefs).toContain('/dashboard');
  });
});
