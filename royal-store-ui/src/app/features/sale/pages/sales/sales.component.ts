import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  inject,
  OnInit,
  computed,
  effect,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { SaleFacade } from '../../facade/sale.facade';
import { CategoryFacade } from '@app/features/category/facade/category.facade';
import { Category } from '@app/features/category/interfaces/category.interface';
import { PosProduct } from '../../interfaces/pos-product.interface';
import { GetPosProductsParams } from '../../interfaces/get-pos-products-params.interface';
import { SaleLineItem } from '../../interfaces/sale-line-item.interface';
import { EMPTY_SALE_CART } from '../../interfaces/sale-cart.interface';
import { singlePosMatch } from '../../interfaces/pos-product-search.util';
import { SalesStatsComponent } from '../../components/sales-stats/sales-stats.component';
import { CategoryFilterComponent } from '../../components/category-filter/category-filter.component';
import { ProductCardComponent } from '../../components/product-card/product-card.component';
import { CurrentSaleComponent } from '../../components/current-sale/current-sale.component';
import { DeviceService } from '@app/core/layout/services/device.service';
import { InfiniteScrollDirective } from '@app/shared/directives/infinite-scroll.directive';
import { NotificationService } from '@app/shared/services/notification.service';
import { DialogManagerService } from '@app/shared/services/dialog.service';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import {
  catchError,
  combineLatest,
  concatMap,
  debounceTime,
  EMPTY,
  filter,
  map,
  Subject,
  take,
} from 'rxjs';
import { CashShiftFacade } from '@app/features/cash-shift/facade/cash-shift.facade';
import { OpenCashShiftComponent } from '@app/features/cash-shift/components/open-cash-shift/open-cash-shift.component';

@Component({
  imports: [
    TranslatePipe,
    ButtonModule,
    SalesStatsComponent,
    CategoryFilterComponent,
    ProductCardComponent,
    CurrentSaleComponent,
    ReactiveFormsModule,
    FormsModule,
    IconFieldModule,
    InputIconModule,
    InputTextModule,
    ToggleSwitchModule,
    InfiniteScrollDirective,
  ],
  templateUrl: './sales.component.html',
  styleUrl: './sales.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SalesComponent implements OnInit {
  private readonly saleFacade = inject(SaleFacade);
  private readonly categoryFacade = inject(CategoryFacade);
  private readonly destroyRef = inject(DestroyRef);
  private readonly notificationService = inject(NotificationService);
  private readonly translateService = inject(TranslateService);
  private readonly cashShiftFacade = inject(CashShiftFacade);
  private readonly dialogManagerService = inject(DialogManagerService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  private readonly list = this.saleFacade.posProductsList;
  protected readonly products = computed(() => this.list().items);
  protected readonly isLoading = computed(() => this.list().isLoading);
  protected readonly isLoadingMore = computed(() => this.list().isLoadingMore);
  protected readonly hasMore = computed(() => this.list().hasMore);
  protected readonly loadMoreFailed = computed(() => this.list().loadMoreFailed);

  /**
   * On phones and tablets the cart sits below the products: loading by itself at the end of the list
   * would keep pushing it away, so there the next page comes from a button.
   */
  protected readonly loadsByButton = inject(DeviceService).isHandheld;
  protected readonly infiniteScrollDisabled = computed(
    () =>
      this.loadsByButton() ||
      !this.hasMore() ||
      this.isLoading() ||
      this.isLoadingMore() ||
      this.loadMoreFailed(),
  );

  private readonly allCategories = toSignal(this.categoryFacade.categories$, {
    initialValue: [] as Category[],
  });
  /** Disabled categories stay in the catalog screen, not in the POS filter. */
  protected readonly categories = computed(() =>
    this.allCategories().filter(category => category.isActive),
  );

  protected readonly selectedCategoryId = signal<string | null>(null);
  protected readonly inStockOnly = signal(true);
  /** Lives in the store, so it is still here when the operator comes back from checkout. */
  protected readonly cart = toSignal(this.saleFacade.cart$, {
    initialValue: EMPTY_SALE_CART,
  });
  protected readonly items = computed(() => this.cart().items);

  protected readonly searchTerm = this.saleFacade.searchTerm;
  /** The search the list follows: what was typed, once the typing pauses. */
  private readonly settledSearch = toSignal(
    toObservable(this.searchTerm).pipe(
      debounceTime(300),
      map(term => term.trim()),
    ),
    { initialValue: this.searchTerm().trim() },
  );

  /**
   * The product Enter would add right now, from what is on screen; null when the search is blank,
   * ambiguous or still loading (Enter then asks the API).
   */
  protected readonly enterTarget = computed(() => {
    const { items, params, isLoading, hasMore } = this.list();
    const term = this.searchTerm().trim();
    const isComplete = !isLoading && !hasMore && (params?.search ?? '') === term;
    return singlePosMatch(items, term, isComplete);
  });

  /** Searches entered before the list caught up, answered one by one so no scan is lost. */
  private readonly lookups = new Subject<GetPosProductsParams>();

  private readonly searchInput =
    viewChild.required<ElementRef<HTMLInputElement>>('searchInput');

  constructor() {
    // The POS opens ready to scan or type: the cursor starts in the product search.
    afterNextRender(() => this.searchInput().nativeElement.focus());

    // Any filter change restarts the list.
    effect(() => {
      const params = this.filters(this.settledSearch());
      untracked(() => this.saleFacade.loadPosProducts(params));
    });

    this.lookups
      .pipe(
        concatMap(params =>
          this.saleFacade.findPosProduct(params).pipe(
            map(product => ({ product, term: params.search })),
            // The error interceptor already told the user; the next scan must still work.
            catchError(() => EMPTY),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe(({ product, term }) => {
        if (product) {
          this.addFoundProduct(product, term ?? '');
        }
      });
  }

  ngOnInit(): void {
    this.categoryFacade.loadCategories();
    this.loadCashShift();
  }

  protected onCategoryChange(categoryId: string | null): void {
    this.selectedCategoryId.set(categoryId);
  }

  protected onInStockOnlyChange(inStockOnly: boolean): void {
    this.inStockOnly.set(inStockOnly);
  }

  protected loadMore(): void {
    this.saleFacade.loadMorePosProducts();
  }

  protected setSearchTerm(term: string): void {
    this.saleFacade.setSearchTerm(term);
  }

  /**
   * Enter on the search adds the product it points at — what a barcode scanner sends after the
   * code. The list waits for the typing debounce and a scanner presses Enter long before that, so a
   * product not on screen yet is asked from the API right away.
   */
  protected addSearchedProduct(event: Event): void {
    const keyboardEvent = event as KeyboardEvent;
    if (keyboardEvent.isComposing) {
      return;
    }

    event.preventDefault();

    const term = this.searchTerm().trim();
    if (!term) {
      return;
    }

    // The next scan replaces this code instead of being typed after it.
    this.searchInput().nativeElement.select();

    const product = this.enterTarget();
    if (product) {
      this.addFoundProduct(product, term);
    } else {
      this.lookups.next(this.filters(term));
    }
  }

  private addFoundProduct(product: PosProduct, term: string): void {
    if (product.soldOut) {
      this.notificationService.warn({
        detail: this.translateService.instant('sale.pos.soldOut', {
          name: product.productName,
        }),
      });
      return;
    }

    this.addProduct(product);
    // Ready for the next item, unless the next code is already being typed.
    if (this.searchTerm().trim() === term) {
      this.saleFacade.setSearchTerm('');
    }
  }

  protected addProduct(product: PosProduct): void {
    if (product.soldOut) {
      return;
    }

    // Untracked products have no ceiling to enforce.
    const stock = product.isStockTracked ? product.stockQuantity : undefined;
    const maxQuantity = stock ?? Infinity;

    this.updateItems(items => {
      const existing = items.find(item => item.variantId === product.variantId);
      if (existing) {
        if (existing.quantity >= maxQuantity) {
          this.notifyStockLimit(product.productName, maxQuantity);
          return items;
        }

        return items.map(item =>
          item.variantId === product.variantId
            ? { ...item, quantity: item.quantity + 1, maxQuantity: stock }
            : item,
        );
      }

      if (maxQuantity < 1) {
        this.notifyStockLimit(product.productName, maxQuantity);
        return items;
      }

      return [
        ...items,
        {
          variantId: product.variantId,
          productId: product.productId,
          name: product.productName,
          variantLabel: product.variantSize
            ? `Size ${product.variantSize.toUpperCase()}`
            : '',
          variantSize: product.variantSize,
          variantColor: product.variantColor,
          unitPrice: product.price,
          quantity: 1,
          maxQuantity: stock,
          coverPhotoUrl: product.coverImage,
          origin: product.origin,
          nationalRate: product.nationalRate,
          federalRate: product.federalRate,
          importedFederalRate: product.importedFederalRate,
          stateRate: product.stateRate,
          municipalRate: product.municipalRate,
        },
      ];
    });
  }

  protected changeQuantity(variantId: string, quantity: number): void {
    const changed = this.items().find(item => item.variantId === variantId);
    const maxQuantity = changed?.maxQuantity ?? Infinity;
    const clampedQuantity = Math.min(quantity, maxQuantity);

    if (clampedQuantity < quantity && changed) {
      this.notifyStockLimit(changed.name, maxQuantity);
    }

    this.updateItems(items =>
      items.map(item =>
        item.variantId === variantId
          ? { ...item, quantity: clampedQuantity }
          : item,
      ),
    );
  }

  protected removeItem(variantId: string): void {
    this.updateItems(items =>
      items.filter(item => item.variantId !== variantId),
    );
  }

  protected goToCheckout(): void {
    this.router.navigate(['checkout'], { relativeTo: this.route });
  }

  private filters(search: string): GetPosProductsParams {
    return {
      categoryId: this.selectedCategoryId() ?? undefined,
      inStockOnly: this.inStockOnly(),
      search,
    };
  }

  private updateItems(update: (items: SaleLineItem[]) => SaleLineItem[]): void {
    const current = this.items();
    const next = update(current);
    if (next !== current) {
      this.saleFacade.setCartItems(next);
    }
  }

  private notifyStockLimit(productName: string, stockQuantity: number): void {
    this.notificationService.warn({
      detail: this.translateService.instant('sale.current.stockLimitReached', {
        name: productName,
        count: stockQuantity,
      }),
    });
  }

  private loadCashShift(): void {
    combineLatest([
      this.cashShiftFacade.currentLoaded$,
      this.cashShiftFacade.current$,
    ])
      .pipe(
        filter(([loaded]) => loaded),
        take(1),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(([, cashShift]) => {
        if (!cashShift) {
          this.openMandatoryCashShiftDialog();
        }
      });
  }

  private openMandatoryCashShiftDialog(): void {
    this.dialogManagerService.open(OpenCashShiftComponent, {
      showHeader: true,
      closable: true,
      closeOnEscape: true,
      dismissableMask: false,
      width: '440px',
      height: 'auto',
    });
  }

  protected clearSale(): void {
    this.saleFacade.clearCart();
  }
}
