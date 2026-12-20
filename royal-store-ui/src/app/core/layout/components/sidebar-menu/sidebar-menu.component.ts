import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { DrawerModule } from 'primeng/drawer';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { LayoutService } from '../../services/layout.service';
import { DeviceService } from '../../services/device.service';
import { FEATURE_FLAGS, FeatureFlag } from '@app/core/feature-flags/feature-flags';
import { AccountFacade } from '@app/features/profile/facade/account.facade';
import { BillingAccessService } from '@app/core/billing-access/billing-access.service';

const LOYALTY_ROUTE = '/loyalty';

interface NavItem {
  readonly labelKey: string;
  readonly icon: string;
  readonly route: string;
  /** `true` keeps the item highlighted only on an exact URL match. */
  readonly exact?: boolean;
  /** Shown only while this flag is on. */
  readonly flag?: FeatureFlag;
}

interface NavGroup {
  readonly id: string;
  readonly labelKey: string;
  readonly items: readonly NavItem[];
}

/**
 * Primary navigation of the authenticated shell.
 *
 * Changed from `p-panelmenu` to a flat, always-visible list: the destinations
 * are few, and an accordion hid half of them behind an extra click while giving
 * no indication of where the user currently is. Each entry is now a
 * `routerLink` with `routerLinkActive`, so the current screen is always marked.
 *
 * Labels come from the translation files (they were hard-coded Portuguese), and
 * the two entries pointing at routes that do not exist (`/dashboard`,
 * `/configuration`) were removed — they could only ever land on the 404
 * redirect.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-sidebar-menu',
  imports: [DrawerModule, RouterLink, RouterLinkActive, TranslatePipe],
  templateUrl: './sidebar-menu.component.html',
  styleUrl: './sidebar-menu.component.scss',
})
export class SidebarMenuComponent {
  private readonly layoutService = inject(LayoutService);
  private readonly device = inject(DeviceService);
  private readonly accountFacade = inject(AccountFacade);
  private readonly flags = inject(FEATURE_FLAGS);
  private readonly billingAccess = inject(BillingAccessService);

  protected readonly isMobile = this.device.isMobile;
  protected readonly visible = this.layoutService.sidebarVisible;

  private readonly groups: readonly NavGroup[] = [
    {
      id: 'overview',
      labelKey: 'layout.nav.overview',
      items: [
        { labelKey: 'layout.nav.dashboard', icon: 'pi pi-home', route: '/dashboard' },
      ],
    },
    {
      id: 'operation',
      labelKey: 'layout.nav.operation',
      items: [
        { labelKey: 'layout.nav.pos', icon: 'pi pi-dollar', route: '/sales', exact: true },
        { labelKey: 'layout.nav.salesHistory', icon: 'pi pi-history', route: '/sales/history' },
        { labelKey: 'layout.nav.cashShift', icon: 'pi pi-money-bill', route: '/cash-shift' },
      ],
    },
    {
      id: 'finance',
      labelKey: 'layout.nav.finance',
      items: [
        // `exact`: without it the expenses entry stays highlighted while the
        // category screen below it is open.
        {
          labelKey: 'layout.nav.expenses',
          icon: 'pi pi-wallet',
          route: '/expenses',
          exact: true,
        },
        {
          labelKey: 'layout.nav.receivables',
          icon: 'pi pi-inbox',
          route: '/receivables',
        },
        {
          labelKey: 'layout.nav.expenseCategories',
          icon: 'pi pi-sitemap',
          route: '/expenses/categories',
        },
        {
          labelKey: 'layout.nav.financialAccounts',
          icon: 'pi pi-building',
          route: '/expenses/financial-accounts',
        },
        { labelKey: 'layout.nav.pricing', icon: 'pi pi-calculator', route: '/pricing' },
      ],
    },
    {
      id: 'catalog',
      labelKey: 'layout.nav.catalog',
      items: [
        // `exact`: keeps products from staying highlighted on the labels screen below it.
        { labelKey: 'layout.nav.products', icon: 'pi pi-box', route: '/products', exact: true },
        { labelKey: 'layout.nav.labels', icon: 'pi pi-print', route: '/products/labels/templates' },
        { labelKey: 'layout.nav.categories', icon: 'pi pi-tags', route: '/categories' },
        { labelKey: 'layout.nav.priceLists', icon: 'pi pi-list', route: '/price-lists' },
        { labelKey: 'layout.nav.costCompositions', icon: 'pi pi-calculator', route: '/cost-compositions' },
        { labelKey: 'layout.nav.suppliers', icon: 'pi pi-truck', route: '/suppliers' },
        { labelKey: 'layout.nav.purchases', icon: 'pi pi-shopping-cart', route: '/purchases' },
      ],
    },
    {
      id: 'relationship',
      labelKey: 'layout.nav.relationship',
      items: [
        { labelKey: 'layout.nav.customers', icon: 'pi pi-id-card', route: '/customers' },
        { labelKey: 'layout.nav.loyalty', icon: 'pi pi-star', route: '/loyalty' },
        { labelKey: 'layout.nav.sellers', icon: 'pi pi-users', route: '/sellers', flag: 'sellers' },
      ],
    },
    {
      id: 'settings',
      labelKey: 'layout.nav.settings',
      items: [
        {
          labelKey: 'layout.nav.paymentMethods',
          icon: 'pi pi-credit-card',
          route: '/payment-methods',
        },
        {
          labelKey: 'layout.nav.taxProfiles',
          icon: 'pi pi-receipt',
          route: '/tax-profile-templates',
          flag: 'fiscal',
        },
        {
          labelKey: 'layout.nav.ibsCbsRules',
          icon: 'pi pi-percentage',
          route: '/ibs-cbs-rules',
          flag: 'fiscal',
        },
        {
          labelKey: 'layout.nav.fiscalIssuer',
          icon: 'pi pi-building',
          route: '/fiscal-issuer',
          flag: 'fiscal',
        },
        { labelKey: 'layout.nav.profile', icon: 'pi pi-user', route: '/profile' },
      ],
    },
  ];

  /**
   * The menu as shown: without unreleased features, nor the fiscal screens while the store lacks the fiscal module,
   * nor "Fidelidade" when the user's preferences turn loyalty off.
   */
  protected readonly visibleGroups = computed<readonly NavGroup[]>(() => {
    const useLoyalty = this.accountFacade.useLoyalty();
    const fiscalIssuing = this.billingAccess.fiscalIssuing();
    return this.groups.map(group => ({
      ...group,
      items: group.items.filter(
        ({ flag, route }) =>
          (!flag || this.flags[flag]) &&
          (flag !== 'fiscal' || fiscalIssuing) &&
          (useLoyalty || route !== LOYALTY_ROUTE),
      ),
    }));
  });

  protected updateVisibility(isVisible: boolean): void {
    this.layoutService.setSidebarState(isVisible);
  }

  /** On a phone the drawer overlays the content, so a tap must close it. */
  protected onNavigate(): void {
    if (this.isMobile()) {
      this.layoutService.setSidebarState(false);
    }
  }
}
