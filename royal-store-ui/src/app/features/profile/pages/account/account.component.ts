import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, NavigationEnd, Router, RouterLink, RouterOutlet } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ConfirmationService } from 'primeng/api';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { TabsModule } from 'primeng/tabs';
import { filter, map, startWith } from 'rxjs';
import { FEATURE_FLAGS, FeatureFlag } from '@app/core/feature-flags/feature-flags';
import { DetailLayoutComponent } from '@app/shared/components/layouts/detail-layout/detail-layout.component';
import { AccountTab } from '../../interfaces/user-account.interface';

interface AccountTabLink {
  value: AccountTab;
  icon: string;
  /** Shown only while this flag is on. */
  flag?: FeatureFlag;
}

const TABS: readonly AccountTabLink[] = [
  { value: 'profile', icon: 'pi pi-user' },
  { value: 'security', icon: 'pi pi-lock', flag: 'accountSecurity' },
  { value: 'billing', icon: 'pi pi-credit-card', flag: 'accountBilling' },
  { value: 'preferences', icon: 'pi pi-sliders-h' },
  { value: 'privacy', icon: 'pi pi-eye-slash' },
];

/**
 * Account shell (`/profile/:tab`) — layout only.
 *
 * Renders the page header, the tab strip and a `<router-outlet>`: each tab is
 * its own child route (see `account.routes.ts`) and loads/saves its own data.
 * Provides the `ConfirmationService` behind `<p-confirmdialog key="account">`,
 * which the tabs reuse.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-account',
  imports: [
    RouterLink,
    RouterOutlet,
    TranslatePipe,
    ConfirmDialogModule,
    TabsModule,
    DetailLayoutComponent,
  ],
  providers: [ConfirmationService],
  templateUrl: './account.component.html',
  styleUrl: './account.component.scss',
})
export class AccountComponent {
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  private readonly flags = inject(FEATURE_FLAGS);

  protected readonly tabs = TABS.filter(({ flag }) => !flag || this.flags[flag]);

  /** Child route path → highlighted tab. */
  protected readonly activeTab = toSignal(
    this.router.events.pipe(
      filter(event => event instanceof NavigationEnd),
      startWith(null),
      // Parent snapshot already holds the child tree; `firstChild.snapshot` is unset until the
      // child route activates (after this constructor runs).
      map(() => (this.route.snapshot?.firstChild?.routeConfig?.path as AccountTab | undefined) ?? 'profile'),
    ),
    { requireSync: true },
  );
}
