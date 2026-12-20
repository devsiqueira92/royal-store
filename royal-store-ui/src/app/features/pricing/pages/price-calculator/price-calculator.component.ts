import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { DialogModule } from 'primeng/dialog';
import { DrawerModule } from 'primeng/drawer';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { SelectButtonModule } from 'primeng/selectbutton';
import { TableModule } from 'primeng/table';
import { TooltipModule } from 'primeng/tooltip';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { catchError, debounceTime, distinctUntilChanged, finalize, map, of, skip } from 'rxjs';
import { ExpenseRecurrenceService } from '@app/features/expense/services/expense-recurrence.service';
import { PaymentMethodFacade } from '@app/features/payment-method/facade/payment-method.facade';
import { PriceListFacade } from '@app/features/price-list/facade/price-list.facade';
import { ProductListItem } from '@app/features/product/interfaces/product-list-item.interface';
import {
  MAX_REPRICED_PRODUCTS,
  ProductDefaultPrice,
  ProductService,
} from '@app/features/product/services/product.service';
import { CASHBACK_FISCAL_TYPE, resolveFiscalType } from '@app/features/sale/interfaces/payment-method-option.const';
import { NotificationService } from '@app/shared/services/notification.service';
import { PricingApplyComponent } from '../../components/pricing-apply/pricing-apply.component';
import { PricingApplyManyComponent } from '../../components/pricing-apply-many/pricing-apply-many.component';
import { PricingFeesComponent, UsualInstallments } from '../../components/pricing-fees/pricing-fees.component';
import { PricingSimulatorComponent } from '../../components/pricing-simulator/pricing-simulator.component';
import { PricingResultComponent } from '../../components/pricing-result/pricing-result.component';
import {
  ExpenseMode,
  FixedExpense,
  PricingInput,
  PricingRow,
  PricingSettings,
} from '../../interfaces/pricing.interface';
import {
  breakEvenRevenue,
  calculatePrice,
  fixedExpenseRate,
  marginAtPrice,
  priceGap,
  recurrenceToFixedExpense,
} from '../../utils/pricing.util';
import { FeeTermsPipe } from '../../pipes/fee-terms.pipe';
import { averageFees } from '../../utils/payment-cost.util';

const SETTINGS_KEY = 'royal-store.pricing-settings';
/** Whether the store-figures panel was left open: a UI preference, apart from the figures. */
const PANEL_KEY = 'royal-store.pricing-panel-open';

/** Products priced per page: the table loads more on demand. */
const PAGE_SIZE = 50;

const DEFAULT_SETTINGS: PricingSettings = {
  expenses: [],
  monthlyRevenue: null,
  expenseMode: 'contribution',
  usualInstallments: {},
  commissionRate: 0,
  marginRate: 20,
  taxRate: 0,
  taxOverrides: {},
};

const readSettings = (): PricingSettings => {
  try {
    const stored = localStorage.getItem(SETTINGS_KEY);
    if (!stored) {
      return DEFAULT_SETTINGS;
    }

    const parsed = JSON.parse(stored) as Partial<PricingSettings>;
    return {
      ...DEFAULT_SETTINGS,
      ...parsed,
      // Settings saved before the mode existed: keep pricing over revenue when one was informed.
      expenseMode: parsed.expenseMode ?? (parsed.monthlyRevenue ? 'revenue' : 'contribution'),
      taxOverrides: parsed.taxOverrides ?? {},
    };
  } catch {
    return DEFAULT_SETTINGS;
  }
};

type ImportStatus = 'idle' | 'loading' | 'empty' | 'failed';

/** Table filter by where the current price stands; `noCost` rows cannot be priced at all. */
export type GapFilter = 'all' | 'below' | 'above' | 'noCost';

/** What a price is built on: the product cost plus its cost composition (074), as in the product form. */
const pricingCost = (product: ProductListItem): number =>
  Math.round((product.baseCostPrice + (product.compositionCost ?? 0)) * 100) / 100;

/** There is a suggestion, and the product does not sell for it yet. */
const canApply = (row: PricingRow): boolean => !row.result.error && row.gap?.position !== 'on';

/**
 * Open on a first visit (nothing configured yet), otherwise as the user left it: the figures are
 * set once, the table is what is read every time.
 */
const readPanelOpen = (): boolean => {
  try {
    const stored = localStorage.getItem(PANEL_KEY);
    return stored === null ? localStorage.getItem(SETTINGS_KEY) === null : stored === 'true';
  } catch {
    return true;
  }
};

/**
 * Suggested sale price by divisor markup, for the whole catalog.
 *
 * Smart component: loads the active products (50 per page), the payment methods and the recurring
 * expenses, holds the store-wide figures as signals and prices every row with `calculatePrice`. Store
 * figures and the per-product tax rates are kept in the browser; the only thing written to the API is a
 * products' prices, when the user applies them.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CurrencyPipe,
    DecimalPipe,
    FormsModule,
    TranslatePipe,
    ButtonModule,
    CheckboxModule,
    DialogModule,
    DrawerModule,
    IconFieldModule,
    InputIconModule,
    InputNumberModule,
    InputTextModule,
    SelectButtonModule,
    TableModule,
    TooltipModule,
    FeeTermsPipe,
    PricingApplyComponent,
    PricingApplyManyComponent,
    PricingFeesComponent,
    PricingResultComponent,
    PricingSimulatorComponent,
  ],
  templateUrl: './price-calculator.component.html',
  styleUrls: ['./price-calculator.component.scss', './price-calculator-table.scss'],
})
export class PriceCalculatorComponent {
  private readonly productService = inject(ProductService);
  private readonly recurrenceService = inject(ExpenseRecurrenceService);
  private readonly paymentMethodFacade = inject(PaymentMethodFacade);
  private readonly priceListFacade = inject(PriceListFacade);
  private readonly notifications = inject(NotificationService);
  private readonly translate = inject(TranslateService);

  private readonly initial = readSettings();

  // -- store-wide figures ------------------------------------------------------

  protected readonly expenses = signal<FixedExpense[]>(this.initial.expenses);
  protected readonly monthlyRevenue = signal<number | null>(this.initial.monthlyRevenue);
  protected readonly expenseMode = signal<ExpenseMode>(this.initial.expenseMode);
  protected readonly importStatus = signal<ImportStatus>('idle');

  protected readonly usualInstallments = signal<Record<string, number>>(this.initial.usualInstallments);
  protected readonly commissionRate = signal<number>(this.initial.commissionRate);
  protected readonly marginRate = signal<number>(this.initial.marginRate);
  protected readonly taxRate = signal<number>(this.initial.taxRate);
  private readonly taxOverrides = signal<Record<string, number>>(this.initial.taxOverrides);

  protected readonly expenseModeOptions: { labelKey: string; value: ExpenseMode }[] = [
    { labelKey: 'pricing.expenses.mode.contribution', value: 'contribution' },
    { labelKey: 'pricing.expenses.mode.revenue', value: 'revenue' },
  ];

  protected readonly isContribution = computed(() => this.expenseMode() === 'contribution');

  protected readonly expensesTotal = computed(() =>
    this.expenses().reduce((sum, expense) => sum + expense.amount, 0),
  );

  /** Share of each price that pays the fixed expenses: none in contribution mode. */
  protected readonly expenseRate = computed(() =>
    this.isContribution() ? 0 : fixedExpenseRate(this.expensesTotal(), this.monthlyRevenue()),
  );

  /** Revenue mode with expenses but no revenue: they would silently weigh 0%. */
  protected readonly revenueMissing = computed(
    () => !this.isContribution() && this.expensesTotal() > 0 && !(this.monthlyRevenue() ?? 0),
  );

  /** Contribution mode: the monthly revenue at which the margin pays the fixed expenses. */
  protected readonly breakEven = computed(() =>
    this.isContribution() ? breakEvenRevenue(this.expensesTotal(), this.marginRate()) : null,
  );

  // -- payment fees ------------------------------------------------------------

  private readonly activeMethods = toSignal(this.paymentMethodFacade.activePaymentMethods$, { initialValue: [] });
  /** Redeeming cashback is not a way of being paid: it has no fees. */
  protected readonly paymentMethods = computed(() =>
    this.activeMethods().filter(method => resolveFiscalType(method.paymentType) !== CASHBACK_FISCAL_TYPE),
  );
  private readonly methodsError = toSignal(this.paymentMethodFacade.error$, { initialValue: null });
  private readonly methodsPending = toSignal(this.paymentMethodFacade.isLoading$, { initialValue: false });
  /** Without the fees every price would come out too low, so it is said next to them. */
  protected readonly methodsFailed = computed(() => !!this.methodsError() && !this.activeMethods().length);
  protected readonly methodsLoading = computed(() => this.methodsPending() && !this.activeMethods().length);

  protected readonly averageFees = computed(() => averageFees(this.paymentMethods(), this.usualInstallments()));

  // -- layout ------------------------------------------------------------------

  protected readonly settingsOpen = signal(readPanelOpen());

  // -- products ----------------------------------------------------------------

  /** Server-side search (name, SKU, variant SKU); restarts the list, debounced. */
  protected readonly search = signal('');
  /** Answers to an older search are dropped: only the latest first page lands. */
  private requestSeq = 0;

  protected readonly products = signal<ProductListItem[]>([]);
  private readonly nextCursor = signal<string | null>(null);
  protected readonly isLoadingProducts = signal(true);
  protected readonly isLoadingMore = signal(false);
  protected readonly loadFailed = signal(false);
  protected readonly hasMore = computed(() => this.nextCursor() !== null);

  protected readonly rows = computed<PricingRow[]>(() => {
    const fees = this.averageFees();
    const defaults = {
      cardRate: fees.rate * 100,
      cardFixed: fees.fixed,
      fixedExpenseRate: this.expenseRate(),
      commissionRate: this.commissionRate(),
      marginRate: this.marginRate(),
    };
    const defaultTax = this.taxRate();
    const overrides = this.taxOverrides();

    return this.products().map(product => {
      const override = overrides[product.id];
      const taxRate = override ?? defaultTax;
      const input: PricingInput = { ...defaults, cost: pricingCost(product), taxRate };
      const result = calculatePrice(input);
      const currentPrice = product.salePrice;

      return {
        product,
        taxRate,
        taxOverridden: override !== undefined,
        input,
        result,
        currentPrice,
        currentMargin: marginAtPrice(currentPrice, input),
        gap: result.error ? null : priceGap(currentPrice, result.price),
      };
    });
  });

  // -- filter by price gap -----------------------------------------------------

  protected readonly gapFilter = signal<GapFilter>('all');

  /** Counts over the loaded rows, for the filter buttons. */
  protected readonly gapCounts = computed<Record<GapFilter, number>>(() => {
    const rows = this.rows();
    return {
      all: rows.length,
      below: rows.filter(row => row.gap?.position === 'below').length,
      above: rows.filter(row => row.gap?.position === 'above').length,
      noCost: rows.filter(row => !(row.input.cost > 0)).length,
    };
  });

  protected readonly visibleRows = computed(() => {
    const filter = this.gapFilter();
    const rows = this.rows();
    switch (filter) {
      case 'all':
        return rows;
      case 'noCost':
        return rows.filter(row => !(row.input.cost > 0));
      default:
        return rows.filter(row => row.gap?.position === filter);
    }
  });

  protected readonly gapFilters: { value: GapFilter; labelKey: string; icon: string }[] = [
    { value: 'all', labelKey: 'pricing.filter.all', icon: 'pi pi-list' },
    { value: 'below', labelKey: 'pricing.filter.below', icon: 'pi pi-arrow-down' },
    { value: 'above', labelKey: 'pricing.filter.above', icon: 'pi pi-arrow-up' },
    { value: 'noCost', labelKey: 'pricing.filter.noCost', icon: 'pi pi-exclamation-circle' },
  ];

  // -- details drawer ----------------------------------------------------------

  private readonly detailsId = signal<string | null>(null);
  protected readonly detailsRow = computed(
    () => this.rows().find(row => row.product.id === this.detailsId()) ?? null,
  );

  // -- selection ---------------------------------------------------------------

  protected readonly canApply = canApply;
  protected readonly maxSelected = MAX_REPRICED_PRODUCTS;
  protected readonly selectedIds = signal<ReadonlySet<string>>(new Set());
  private readonly selectableRows = computed(() => this.visibleRows().filter(canApply));
  /** Only what is on screen: a ticked row hidden by a filter is not repriced behind the user's back. */
  protected readonly selectedRows = computed(() =>
    this.selectableRows().filter(row => this.selectedIds().has(row.product.id)),
  );
  protected readonly hasSelectable = computed(() => this.selectableRows().length > 0);
  protected readonly allSelected = computed(
    () => this.hasSelectable() && this.selectedRows().length === this.selectableRows().length,
  );

  // -- applying prices ---------------------------------------------------------

  private readonly applyId = signal<string | null>(null);
  protected readonly applyRow = computed(
    () => this.rows().find(row => row.product.id === this.applyId() && !row.result.error) ?? null,
  );
  protected readonly applyingMany = signal(false);
  protected readonly applyMany = viewChild(PricingApplyManyComponent);
  protected readonly isApplying = signal(false);
  protected readonly priceLists = toSignal(this.priceListFacade.priceLists$, { initialValue: [] });
  private readonly listsPending = toSignal(this.priceListFacade.isLoading$, { initialValue: false });
  protected readonly listsLoading = computed(() => this.listsPending() && !this.priceLists().length);

  constructor() {
    this.loadProducts();
    this.loadPaymentMethods();

    toObservable(this.search)
      .pipe(
        skip(1),
        map(term => term.trim()),
        debounceTime(300),
        distinctUntilChanged(),
        takeUntilDestroyed(),
      )
      .subscribe(() => this.loadProducts());

    effect(() => {
      const open = this.settingsOpen();
      try {
        localStorage.setItem(PANEL_KEY, String(open));
      } catch {
        // Storage unavailable: the panel just opens by default next time.
      }
    });

    effect(() => {
      const settings: PricingSettings = {
        expenses: this.expenses(),
        monthlyRevenue: this.monthlyRevenue(),
        expenseMode: this.expenseMode(),
        usualInstallments: this.usualInstallments(),
        commissionRate: this.commissionRate(),
        marginRate: this.marginRate(),
        taxRate: this.taxRate(),
        taxOverrides: this.taxOverrides(),
      };

      try {
        localStorage.setItem(SETTINGS_KEY, JSON.stringify(settings));
      } catch {
        // Storage unavailable (private mode, quota): the calculator still works.
      }
    });
  }

  // -- products ----------------------------------------------------------------

  /** First page (`append` false) or the next one. */
  protected loadProducts(append = false): void {
    const cursor = append ? this.nextCursor() : null;
    if (append && !cursor) {
      return;
    }

    const seq = append ? this.requestSeq : ++this.requestSeq;
    const loading = append ? this.isLoadingMore : this.isLoadingProducts;
    loading.set(true);
    this.loadFailed.set(false);

    const search = this.search().trim() || undefined;
    this.productService
      .getAll({ isActive: true, search }, { pageSize: PAGE_SIZE, cursor: cursor ?? undefined })
      .pipe(
        catchError(() => {
          if (seq === this.requestSeq) {
            this.loadFailed.set(true);
          }
          return of(null);
        }),
        finalize(() => {
          if (seq === this.requestSeq) {
            loading.set(false);
          }
        }),
      )
      .subscribe(page => {
        // A newer search started meanwhile: this page belongs to the old one.
        if (!page || seq !== this.requestSeq) {
          return;
        }
        this.products.update(products => (append ? [...products, ...page.items] : page.items));
        this.nextCursor.set(page.nextCursor);
      });
  }

  /** A rate equal to the default (or cleared) drops the override: the row follows the default again. */
  protected setProductTax(productId: string, rate: number | null): void {
    this.taxOverrides.update(overrides => {
      const rest = { ...overrides };
      delete rest[productId];
      return rate === null || rate === this.taxRate() ? rest : { ...rest, [productId]: rate };
    });
  }

  protected resetProductTax(productId: string): void {
    this.setProductTax(productId, null);
  }

  protected openDetails(productId: string): void {
    this.detailsId.set(productId);
  }

  protected closeDetails(): void {
    this.detailsId.set(null);
  }

  // -- selection ---------------------------------------------------------------

  protected select(productId: string, selected: boolean): void {
    this.selectedIds.update(ids => {
      const next = new Set(ids);
      if (selected) {
        next.add(productId);
      } else {
        next.delete(productId);
      }
      return next;
    });
  }

  protected selectAll(selected: boolean): void {
    this.selectedIds.set(new Set(selected ? this.selectableRows().map(row => row.product.id) : []));
  }

  // -- applying prices ---------------------------------------------------------

  protected openApply(productId: string): void {
    // Read again on every opening: the percentages shown are the ones about to be used.
    this.priceListFacade.loadPriceLists();
    this.applyId.set(productId);
  }

  protected closeApply(): void {
    this.applyId.set(null);
  }

  protected openApplyMany(): void {
    this.priceListFacade.loadPriceLists();
    this.applyingMany.set(true);
  }

  protected applyPrice({ id, name }: ProductListItem, salePrice: number): void {
    this.savePrices([{ productId: id, salePrice }], name, () => {
      if (this.applyId() === id) {
        this.closeApply();
      }
    });
  }

  protected saveMany(prices: readonly ProductDefaultPrice[]): void {
    this.savePrices(prices, this.translate.instant('pricing.applyMany.saved', { count: prices.length }), () => {
      this.applyingMany.set(false);
      this.selectAll(false);
    });
  }

  /** A refusal is told by the error interceptor; the dialog stays open to try again. */
  private savePrices(prices: readonly ProductDefaultPrice[], detail: string, onSaved: () => void): void {
    this.isApplying.set(true);

    this.productService
      .setDefaultPrices(prices)
      .pipe(finalize(() => this.isApplying.set(false)))
      .subscribe({
        next: () => {
          const saved = new Map(prices.map(({ productId, salePrice }) => [productId, salePrice]));
          this.products.update(products =>
            products.map(product => ({ ...product, salePrice: saved.get(product.id) ?? product.salePrice })),
          );
          onSaved();
          this.notifications.success({ summary: this.translate.instant('pricing.apply.saved'), detail });
        },
        error: () => undefined,
      });
  }

  // -- expenses ----------------------------------------------------------------

  protected addExpense(): void {
    this.expenses.update(expenses => [
      ...expenses,
      { id: crypto.randomUUID(), description: '', amount: 0, recurrenceId: null },
    ]);
  }

  protected updateExpense(id: string, patch: Partial<FixedExpense>): void {
    this.expenses.update(expenses =>
      expenses.map(expense => (expense.id === id ? { ...expense, ...patch } : expense)),
    );
  }

  protected removeExpense(id: string): void {
    this.expenses.update(expenses => expenses.filter(expense => expense.id !== id));
  }

  /**
   * Brings in the active recurring templates as monthly amounts. Rows imported
   * before are replaced, so a second import refreshes instead of duplicating;
   * rows typed by hand are left alone.
   */
  protected importRecurrences(): void {
    this.importStatus.set('loading');

    this.recurrenceService
      .getAll(true)
      .pipe(
        map(list => list.items.filter(item => item.isActive).map(recurrenceToFixedExpense)),
        catchError(() => of(null)),
      )
      .subscribe(imported => {
        if (imported === null) {
          this.importStatus.set('failed');
          return;
        }

        this.importStatus.set(imported.length ? 'idle' : 'empty');
        this.expenses.update(expenses => [
          ...expenses.filter(expense => !expense.recurrenceId),
          ...imported,
        ]);
      });
  }

  // -- payment fees ------------------------------------------------------------

  protected loadPaymentMethods(): void {
    this.paymentMethodFacade.loadPaymentMethods();
  }

  protected setUsualInstallments({ methodId, count }: UsualInstallments): void {
    this.usualInstallments.update(usual => ({ ...usual, [methodId]: count }));
  }
}
