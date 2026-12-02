import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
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
import { ProductListItem } from '@app/features/product/interfaces/product-list-item.interface';
import { ProductService } from '@app/features/product/services/product.service';
import { PricingResultComponent } from '../../components/pricing-result/pricing-result.component';
import {
  CardFee,
  CardFeeMethod,
  ExpenseMode,
  FixedExpense,
  PriceGap,
  PricingInput,
  PricingResult,
  PricingSettings,
} from '../../interfaces/pricing.interface';
import {
  breakEvenRevenue,
  calculatePrice,
  fixedExpenseRate,
  marginAtPrice,
  priceGap,
  profitByMethod,
  recurrenceToFixedExpense,
  weightedCardRate,
} from '../../utils/pricing.util';

const SETTINGS_KEY = 'royal-store.pricing-settings';
/** Whether the store-figures panel was left open: a UI preference, apart from the figures. */
const PANEL_KEY = 'royal-store.pricing-panel-open';

/** Products priced per page: the table loads more on demand. */
const PAGE_SIZE = 50;

const DEFAULT_SETTINGS: PricingSettings = {
  expenses: [],
  monthlyRevenue: null,
  expenseMode: 'contribution',
  fees: [
    { method: 'debit', rate: 0, share: 0 },
    { method: 'credit', rate: 0, share: 0 },
    { method: 'pix', rate: 0, share: 0 },
  ],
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

/** One product priced with the store's figures and its own cost and tax. */
export interface PricingRow {
  product: ProductListItem;
  taxRate: number;
  /** The tax was typed for this product instead of coming from the store default. */
  taxOverridden: boolean;
  input: PricingInput;
  result: PricingResult;
  currentPrice: number | null;
  currentMargin: number | null;
  gap: PriceGap | null;
}

/**
 * Suggested sale price by divisor markup, for the whole catalog.
 *
 * Smart component: loads the active products (50 per page) and the recurring expenses, holds the
 * store-wide figures as signals and prices every row with `calculatePrice`. Store figures and the
 * per-product tax rates are kept in the browser; nothing here is written to the API.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CurrencyPipe,
    DecimalPipe,
    FormsModule,
    TranslatePipe,
    ButtonModule,
    DrawerModule,
    IconFieldModule,
    InputIconModule,
    InputNumberModule,
    InputTextModule,
    SelectButtonModule,
    TableModule,
    TooltipModule,
    PricingResultComponent,
  ],
  templateUrl: './price-calculator.component.html',
  styleUrl: './price-calculator.component.scss',
})
export class PriceCalculatorComponent {
  private readonly productService = inject(ProductService);
  private readonly recurrenceService = inject(ExpenseRecurrenceService);

  private readonly initial = readSettings();

  // -- store-wide figures ------------------------------------------------------

  protected readonly expenses = signal<FixedExpense[]>(this.initial.expenses);
  protected readonly monthlyRevenue = signal<number | null>(this.initial.monthlyRevenue);
  protected readonly expenseMode = signal<ExpenseMode>(this.initial.expenseMode);
  protected readonly importStatus = signal<ImportStatus>('idle');

  protected readonly fees = signal<CardFee[]>(this.initial.fees);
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

  protected readonly cardRate = computed(() => weightedCardRate(this.fees()));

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
    const defaults = {
      cardRate: this.cardRate(),
      fixedExpenseRate: this.expenseRate(),
      commissionRate: this.commissionRate(),
      marginRate: this.marginRate(),
    };
    const defaultTax = this.taxRate();
    const overrides = this.taxOverrides();

    return this.products().map(product => {
      const override = overrides[product.id];
      const taxRate = override ?? defaultTax;
      const input: PricingInput = { ...defaults, cost: product.baseCostPrice, taxRate };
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
      noCost: rows.filter(row => !(row.product.baseCostPrice > 0)).length,
    };
  });

  protected readonly visibleRows = computed(() => {
    const filter = this.gapFilter();
    const rows = this.rows();
    switch (filter) {
      case 'all':
        return rows;
      case 'noCost':
        return rows.filter(row => !(row.product.baseCostPrice > 0));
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
  protected readonly detailsMethods = computed(() => {
    const row = this.detailsRow();
    return row && !row.result.error ? profitByMethod(row.result.price, row.input, this.fees()) : [];
  });

  constructor() {
    this.loadProducts();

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
        fees: this.fees(),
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

  // -- card fees ---------------------------------------------------------------

  protected updateFee(method: CardFeeMethod, patch: Partial<CardFee>): void {
    this.fees.update(fees => fees.map(fee => (fee.method === method ? { ...fee, ...patch } : fee)));
  }
}
