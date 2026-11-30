import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, NavigationEnd, Router, RouterLink, RouterOutlet } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ConfirmationService } from 'primeng/api';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { MessageModule } from 'primeng/message';
import { TabsModule } from 'primeng/tabs';
import { filter, map, startWith } from 'rxjs';
import { DetailLayoutComponent } from '@app/shared/components/layouts/detail-layout/detail-layout.component';
import { AccountTab } from '../../interfaces/user-account.interface';
import { MOCK_CURRENT_PASSWORD } from '../../services/user-account-mock.service';

interface AccountTabLink {
  value: AccountTab;
  icon: string;
}

const TABS: readonly AccountTabLink[] = [
  { value: 'profile', icon: 'pi pi-user' },
  { value: 'security', icon: 'pi pi-lock' },
  { value: 'billing', icon: 'pi pi-credit-card' },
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
    MessageModule,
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

  protected readonly tabs = TABS;
  protected readonly mockPassword = MOCK_CURRENT_PASSWORD;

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
