import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, inject, signal, untracked } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { DatePickerModule } from 'primeng/datepicker';
import { MessageModule } from 'primeng/message';
import { map, startWith } from 'rxjs';
import { AccountFacade } from '@app/features/profile/facade/account.facade';
import { AuthFacade } from '@app/core/auth/facade/auth.facade';
import { FEATURE_FLAGS } from '@app/core/feature-flags/feature-flags';
import { BillingAccessService } from '@app/core/billing-access/billing-access.service';
import { TaxProfileTemplateFacade } from '@app/core/tax-profile-template/facade/tax-profile-template.facade';
import { SetupTask, TaxProfileStatus } from '../../interfaces/home.interface';
import { DashboardSetupChecklistComponent } from '../../components/dashboard-setup-checklist/dashboard-setup-checklist.component';
import { DashboardWelcomeComponent, DayPeriod } from '../../components/dashboard-welcome/dashboard-welcome.component';
import { DashboardUpcomingPayablesComponent } from '../../components/dashboard-upcoming-payables/dashboard-upcoming-payables.component';
import { DashboardStagnantProductsComponent } from '../../components/dashboard-stagnant-products/dashboard-stagnant-products.component';
import { DashboardAtRiskCustomersComponent } from '../../components/dashboard-at-risk-customers/dashboard-at-risk-customers.component';
import { DashboardTaxProfileStatusComponent } from '../../components/dashboard-tax-profile-status/dashboard-tax-profile-status.component';
import { DashboardFacade } from '../../facade/dashboard.facade';
import { SalesDashboardRequest } from '../../interfaces/sales-dashboard.interface';
import { DashboardKpiCardComponent, DeltaPolarity } from '../../components/dashboard-kpi-card/dashboard-kpi-card.component';
import { DashboardRevenueChartComponent } from '../../components/dashboard-revenue-chart/dashboard-revenue-chart.component';
import { DashboardPaymentMixComponent } from '../../components/dashboard-payment-mix/dashboard-payment-mix.component';
import { DashboardCategoryBreakdownComponent } from '../../components/dashboard-category-breakdown/dashboard-category-breakdown.component';
import { DashboardHourlyChartComponent } from '../../components/dashboard-hourly-chart/dashboard-hourly-chart.component';
import { DashboardTopProductsComponent } from '../../components/dashboard-top-products/dashboard-top-products.component';
import { DashboardStockAlertsComponent } from '../../components/dashboard-stock-alerts/dashboard-stock-alerts.component';
import { dateToMonth, Delta, deltaOf, monthLabel, monthToDate } from '../../utils/dashboard.util';

interface KpiCard {
  readonly id: string;
  readonly labelKey: string;
  readonly icon: string;
  readonly value: string | null;
  readonly delta: Delta | null;
  readonly polarity: DeltaPolarity;
  readonly hint: string | null;
  readonly sparkline: readonly number[] | null;
}

const BROWSER_TIME_ZONE = Intl.DateTimeFormat().resolvedOptions().timeZone;

/**
 * Home page (`/dashboard`), the landing screen after sign-in: a welcome panel, what needs attention
 * (payables due, stagnant products, at-risk customers and — with the fiscal module — the tax profile), then the store's
 * month against a comparison month.
 *
 * Smart component: owns the period (month + comparison month), resolves the time zone (the user's
 * preference, else the browser's), loads through the facades and formats the headline figures. Every
 * panel below is presentational.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-dashboard',
  imports: [
    FormsModule,
    TranslatePipe,
    ButtonModule,
    DatePickerModule,
    MessageModule,
    DashboardKpiCardComponent,
    DashboardRevenueChartComponent,
    DashboardPaymentMixComponent,
    DashboardCategoryBreakdownComponent,
    DashboardHourlyChartComponent,
    DashboardTopProductsComponent,
    DashboardStockAlertsComponent,
    DashboardWelcomeComponent,
    DashboardUpcomingPayablesComponent,
    DashboardStagnantProductsComponent,
    DashboardAtRiskCustomersComponent,
    DashboardTaxProfileStatusComponent,
    DashboardSetupChecklistComponent,
  ],
  providers: [CurrencyPipe, DecimalPipe],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss',
})
export class DashboardComponent {
  private readonly facade = inject(DashboardFacade);
  private readonly accountFacade = inject(AccountFacade);
  private readonly translate = inject(TranslateService);
  private readonly currency = inject(CurrencyPipe);
  private readonly decimal = inject(DecimalPipe);
  private readonly authFacade = inject(AuthFacade);
  private readonly taxProfileFacade = inject(TaxProfileTemplateFacade);

  private readonly flags = inject(FEATURE_FLAGS);
  /** The store has the fiscal module: its tax-profile card and setup tasks are shown. */
  protected readonly fiscalEnabled = inject(BillingAccessService).fiscalIssuing;

  protected readonly today = new Date();
  protected readonly sales = this.facade.sales;
  protected readonly isLoading = this.facade.isLoading;
  protected readonly error = this.facade.error;

  /** `yyyy-MM`. */
  protected readonly month = signal(dateToMonth(this.today));
  /** `yyyy-MM`; null → the month before `month` (the API default). */
  protected readonly compareMonth = signal<string | null>(null);

  protected readonly effectiveCompareMonth = computed(() => {
    const chosen = this.compareMonth();
    if (chosen) {
      return chosen;
    }
    const date = monthToDate(this.month());
    return dateToMonth(new Date(date.getFullYear(), date.getMonth() - 1, 1));
  });

  protected readonly monthDate = computed(() => monthToDate(this.month()));
  protected readonly compareDate = computed(() => monthToDate(this.effectiveCompareMonth()));

  // ── Home ────────────────────────────────────────────────────────────────────────────────────

  private readonly user = toSignal(this.authFacade.user$, { initialValue: null });

  /** First name of the signed-in user. */
  protected readonly firstName = computed(() => {
    const fullName = this.user()?.fullName?.trim();
    return fullName ? fullName.split(/\s+/)[0] : null;
  });

  protected readonly dayPeriod: DayPeriod =
    this.today.getHours() < 12 ? 'morning' : this.today.getHours() < 18 ? 'afternoon' : 'evening';

  protected readonly upcomingExpenses = this.facade.upcomingExpenses;
  protected readonly upcomingExpensesLoading = this.facade.upcomingExpensesLoading;
  protected readonly upcomingExpensesError = this.facade.upcomingExpensesError;

  protected readonly stagnantProducts = this.facade.stagnantProducts;
  protected readonly stagnantProductsLoading = this.facade.stagnantProductsLoading;
  protected readonly stagnantProductsError = this.facade.stagnantProductsError;
  protected readonly atRiskCustomers = this.facade.atRiskCustomers;
  protected readonly atRiskCustomersLoading = this.facade.atRiskCustomersLoading;
  protected readonly atRiskCustomersError = this.facade.atRiskCustomersError;

  private readonly taxTemplates = toSignal(this.taxProfileFacade.templates$, { initialValue: [] });
  private readonly taxTemplatesLoading = toSignal(this.taxProfileFacade.isLoading$, { initialValue: false });
  private readonly taxTemplatesError = toSignal(this.taxProfileFacade.error$, { initialValue: null });

  protected readonly activeTaxProfiles = computed(() => this.taxTemplates().filter(t => t.isActive).length);

  protected readonly taxProfileStatus = computed<TaxProfileStatus>(() => {
    if (this.taxTemplatesLoading()) {
      return 'loading';
    }
    if (this.taxTemplatesError()) {
      return 'error';
    }
    return this.activeTaxProfiles() > 0 ? 'ok' : 'missing';
  });

  private readonly setupChecklist = this.facade.setupChecklist;
  protected readonly setupChecklistError = this.facade.setupChecklistError;
  /** Skeleton only on the first load: a refetch keeps the list on screen. */
  protected readonly setupChecklistLoading = computed(
    () => this.facade.setupChecklistLoading() && !this.setupChecklist(),
  );

  /** Fiscal tasks only while their screens exist (the fiscal module). */
  protected readonly setupTasks = computed<SetupTask[]>(() => {
    const c = this.setupChecklist();
    const tasks: (SetupTask | false)[] = [
      { id: 'profileDocument', route: '/profile/profile', done: !!c?.hasProfileDocument },
      this.fiscalEnabled() && { id: 'ibsCbsRule', route: '/ibs-cbs-rules', done: !!c?.hasIbsCbsRule },
      this.fiscalEnabled() && { id: 'taxProfile', route: '/tax-profile-templates', done: !!c?.hasTaxProfile },
      { id: 'category', route: '/categories', done: !!c?.hasCategory },
      { id: 'product', route: '/products', done: !!c?.hasProduct },
      this.flags.fiscal &&
        this.flags.accountBilling && { id: 'billingDetails', route: '/profile/billing', done: !!c?.hasBillingDetails },
    ];
    return tasks.filter((task): task is SetupTask => !!task);
  });

  /** Leaves the page once every task is done. */
  protected readonly showSetupChecklist = computed(
    () => !this.setupChecklist() || this.setupTasks().some(task => !task.done),
  );

  // ── Sales ───────────────────────────────────────────────────────────────────────────────────

  private readonly lang = toSignal(
    this.translate.onLangChange.pipe(
      map(event => event.lang),
      startWith(this.translate.getCurrentLang() ?? 'pt'),
    ),
    { initialValue: 'pt' },
  );

  /** "Segunda-feira, 14 de dezembro de 2026". */
  protected readonly todayLabel = computed(() => {
    const label = new Intl.DateTimeFormat(this.lang() === 'en' ? 'en-US' : 'pt-BR', { dateStyle: 'full' }).format(this.today);
    return label.charAt(0).toUpperCase() + label.slice(1);
  });

  protected readonly monthLabel = computed(() => monthLabel(this.month(), this.lang()));
  protected readonly compareLabel = computed(() => monthLabel(this.effectiveCompareMonth(), this.lang()));
  protected readonly vsLabel = computed(() => {
    this.lang();
    return this.translate.instant('dashboard.kpi.vs', { month: this.compareLabel() });
  });

  /** Equal requests (e.g. the preference arrives with the browser's own zone) do not refetch. */
  private readonly request = computed<SalesDashboardRequest>(
    () => ({
      month: this.month(),
      compareMonth: this.compareMonth(),
      timeZone: this.accountFacade.preferences()?.timeZone ?? BROWSER_TIME_ZONE,
    }),
    {
      equal: (a, b) =>
        a.month === b.month && a.compareMonth === b.compareMonth && a.timeZone === b.timeZone,
    },
  );

  /** Shown next to the title: what is being compared with what — and up to which day. */
  protected readonly periodNote = computed(() => {
    this.lang();
    const sales = this.sales();
    if (sales?.isMonthInProgress) {
      return this.translate.instant('dashboard.period.inProgress', {
        day: sales.cutOffDay,
        month: this.monthLabel(),
        compare: this.compareLabel(),
      });
    }
    return this.translate.instant('dashboard.period.full', {
      month: this.monthLabel(),
      compare: this.compareLabel(),
    });
  });

  protected readonly kpis = computed<KpiCard[]>(() => {
    this.lang();
    const sales = this.sales();
    const c = sales?.current;
    const p = sales?.previous;
    const money = (value: number) => this.currency.transform(value) ?? '';
    const count = (value: number, digits = '1.0-0') => this.decimal.transform(value, digits) ?? '';

    return [
      {
        id: 'revenue',
        labelKey: 'dashboard.kpi.revenue',
        icon: 'pi pi-dollar',
        value: c ? money(c.revenue) : null,
        delta: c && p ? deltaOf(c.revenue, p.revenue) : null,
        polarity: 'positive',
        hint: null,
        sparkline: sales ? sales.daily.filter(d => d.revenue !== null).map(d => d.revenue!) : null,
      },
      {
        id: 'sales',
        labelKey: 'dashboard.kpi.sales',
        icon: 'pi pi-shopping-cart',
        value: c ? count(c.salesCount) : null,
        delta: c && p ? deltaOf(c.salesCount, p.salesCount) : null,
        polarity: 'positive',
        hint: c ? this.translate.instant('dashboard.kpi.identifiedCustomers', { count: c.identifiedCustomers }) : null,
        sparkline: null,
      },
      {
        id: 'ticket',
        labelKey: 'dashboard.kpi.averageTicket',
        icon: 'pi pi-receipt',
        value: c ? money(c.averageTicket) : null,
        delta: c && p ? deltaOf(c.averageTicket, p.averageTicket) : null,
        polarity: 'positive',
        hint: null,
        sparkline: null,
      },
      {
        id: 'items',
        labelKey: 'dashboard.kpi.itemsSold',
        icon: 'pi pi-box',
        value: c ? count(c.itemsSold, '1.0-2') : null,
        delta: c && p ? deltaOf(c.itemsSold, p.itemsSold) : null,
        polarity: 'positive',
        hint: c && c.salesCount
          ? this.translate.instant('dashboard.kpi.itemsPerSale', { value: count(c.itemsSold / c.salesCount, '1.1-1') })
          : null,
        sparkline: null,
      },
      {
        id: 'fees',
        labelKey: 'dashboard.kpi.paymentFees',
        icon: 'pi pi-credit-card',
        value: c ? money(c.paymentFees) : null,
        delta: c && p ? deltaOf(c.paymentFees, p.paymentFees) : null,
        // Fees grow with the sales, so the change is shown without a verdict.
        polarity: 'neutral',
        hint: c && c.paymentFees > 0
          ? [
              this.translate.instant('dashboard.kpi.feeRate', { value: count((c.paymentFees / c.revenue) * 100, '1.1-1') }),
              ...(c.paymentFeesPassedOn > 0
                ? [this.translate.instant('dashboard.kpi.feesPassedOn', { value: money(c.paymentFeesPassedOn) })]
                : []),
            ].join(' · ')
          : null,
        sparkline: null,
      },
      {
        id: 'profit',
        labelKey: 'dashboard.kpi.grossProfit',
        icon: 'pi pi-chart-line',
        value: c ? money(c.grossProfit) : null,
        delta: c && p ? deltaOf(c.grossProfit, p.grossProfit) : null,
        polarity: 'positive',
        hint: c ? this.translate.instant('dashboard.kpi.margin', { value: count(c.marginPercentage, '1.1-1') }) : null,
        sparkline: null,
      },
      {
        id: 'discounts',
        labelKey: 'dashboard.kpi.discounts',
        icon: 'pi pi-percentage',
        value: c ? money(c.discounts) : null,
        delta: c && p ? deltaOf(c.discounts, p.discounts) : null,
        // More discount is not good or bad by itself — the change is shown without a verdict.
        polarity: 'neutral',
        hint: c && c.revenue + c.discounts > 0
          ? this.translate.instant('dashboard.kpi.discountRate', {
              value: count((c.discounts / (c.revenue + c.discounts)) * 100, '1.1-1'),
            })
          : null,
        sparkline: null,
      },
    ];
  });

  constructor() {
    this.loadSetupChecklist();
    this.loadUpcomingExpenses();
    this.loadStagnantProducts();
    this.loadAtRiskCustomers();
    // The module is known once the billing access loads: the card's data follows it.
    effect(() => {
      if (this.fiscalEnabled()) {
        untracked(() => this.loadTaxProfiles());
      }
    });

    effect(() => {
      const request = this.request();
      untracked(() => this.facade.loadSales(request));
    });
  }

  protected onMonthChange(date: Date | null): void {
    if (!date) {
      return;
    }
    const month = dateToMonth(date);
    this.month.set(month);
    // A comparison equal to the new month would be rejected: fall back to the month before.
    if (this.compareMonth() === month) {
      this.compareMonth.set(null);
    }
  }

  protected onCompareChange(date: Date | null): void {
    const month = date ? dateToMonth(date) : null;
    this.compareMonth.set(month && month !== this.month() ? month : null);
  }

  protected reload(): void {
    this.facade.loadSales(this.request());
  }

  protected loadSetupChecklist(): void {
    this.facade.loadSetupChecklist();
  }

  protected loadUpcomingExpenses(): void {
    this.facade.loadUpcomingExpenses();
  }

  protected loadStagnantProducts(): void {
    this.facade.loadStagnantProducts();
  }

  protected loadAtRiskCustomers(): void {
    this.facade.loadAtRiskCustomers();
  }

  protected loadTaxProfiles(): void {
    this.taxProfileFacade.loadTemplates();
  }
}
