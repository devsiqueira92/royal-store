import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  inject,
  OnInit,
  computed,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { SaleFacade } from '../../facade/sale.facade';
import { CategoryFacade } from '@app/features/category/facade/category.facade';
import { Category } from '@app/features/category/interfaces/category.interface';
import { PosProduct } from '../../interfaces/pos-product.interface';
import { SaleLineItem } from '../../interfaces/sale-line-item.interface';
import { EMPTY_SALE_CART } from '../../interfaces/sale-cart.interface';
import { singlePosMatch } from '../../interfaces/pos-product-search.util';
import { SalesStatsComponent } from '../../components/sales-stats/sales-stats.component';
import { CategoryFilterComponent } from '../../components/category-filter/category-filter.component';
import { ProductCardComponent } from '../../components/product-card/product-card.component';
import { CurrentSaleComponent } from '../../components/current-sale/current-sale.component';
import { NotificationService } from '@app/shared/services/notification.service';
import { DialogManagerService } from '@app/shared/services/dialog.service';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { combineLatest, filter, take, tap } from 'rxjs';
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

  protected readonly products = toSignal(this.saleFacade.filteredPosProducts$, {
    initialValue: [] as PosProduct[],
  });

  // still resolves while the operator has unrelated text typed into the search box.
  private readonly allProducts = toSignal(this.saleFacade.posProducts$, {
    initialValue: [] as PosProduct[],
  });
  protected readonly isLoading = toSignal(this.saleFacade.isLoadingProducts$, {
    initialValue: false,
  });
  protected readonly categories = toSignal(this.categoryFacade.categories$, {
    initialValue: [] as Category[],
  });

  protected readonly selectedCategoryId = signal<string | null>(null);
  /** Lives in the store, so it is still here when the operator comes back from checkout. */
  protected readonly cart = toSignal(this.saleFacade.cart$, {
    initialValue: EMPTY_SALE_CART,
  });
  protected readonly items = computed(() => this.cart().items);

  /** Stock ceiling per variant; untracked variants are absent (no limit). */
  protected readonly stockLimits = computed<Readonly<Record<string, number>>>(() =>
    Object.fromEntries(
      this.allProducts()
        .filter(product => product.isStockTracked)
        .map(product => [product.variantId, product.stockQuantity]),
    ),
  );
  protected readonly searchTerm = this.saleFacade.searchTerm;

  /** The product Enter would add right now; null when the search is blank or ambiguous. */
  protected readonly enterTarget = computed(() =>
    singlePosMatch(this.allProducts(), this.searchTerm()),
  );

  private readonly searchInput =
    viewChild.required<ElementRef<HTMLInputElement>>('searchInput');

  constructor() {
    // The POS opens ready to scan or type: the cursor starts in the product search.
    afterNextRender(() => this.searchInput().nativeElement.focus());
  }

  ngOnInit(): void {
    this.categoryFacade.loadCategories();
    this.saleFacade.loadPosProducts();
    this.loadCashShift();
  }

  protected onCategoryChange(categoryId: string | null): void {
    this.selectedCategoryId.set(categoryId);
    this.saleFacade.loadPosProducts(categoryId ?? undefined);
  }

  protected setSearchTerm(term: string): void {
    this.saleFacade.setSearchTerm(term);
  }

  /**
   * Enter on the search adds the product it points at — what a barcode scanner sends after the
   * code. Matched on the full list right away: the grid below waits for the typing debounce, and a
   * scanner presses Enter long before that.
   */
  protected addSearchedProduct(event: Event): void {
    const keyboardEvent = event as KeyboardEvent;
    if (keyboardEvent.isComposing) {
      return;
    }

    event.preventDefault();

    const product = this.enterTarget();
    if (!product) {
      return;
    }

    if (product.soldOut) {
      this.notificationService.warn({
        detail: this.translateService.instant('sale.pos.soldOut', {
          name: product.productName,
        }),
      });
      return;
    }

    this.addProduct(product);
    // Ready for the next item: the scanner (or the cashier) types the next code into an empty box.
    this.saleFacade.setSearchTerm('');
  }

  protected addProduct(product: PosProduct): void {
    if (product.soldOut) {
      return;
    }

    const maxQuantity = this.maxQuantity(product);

    this.updateItems(items => {
      const existing = items.find(item => item.variantId === product.variantId);
      if (existing) {
        if (existing.quantity >= maxQuantity) {
          this.notifyStockLimit(product.productName, maxQuantity);
          return items;
        }

        return items.map(item =>
          item.variantId === product.variantId
            ? { ...item, quantity: item.quantity + 1 }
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
    const product = this.allProducts().find(p => p.variantId === variantId);
    const maxQuantity = product ? this.maxQuantity(product) : Infinity;
    const clampedQuantity = Math.min(quantity, maxQuantity);

    if (clampedQuantity < quantity && product) {
      this.notifyStockLimit(product.productName, maxQuantity);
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

  private updateItems(
    update: (items: SaleLineItem[]) => SaleLineItem[],
  ): void {
    const current = this.items();
    const next = update(current);
    if (next !== current) {
      this.saleFacade.setCartItems(next);
    }
  }

  // Untracked products (isStockTracked = false) have no ceiling to enforce.
  private maxQuantity(product: PosProduct): number {
    return product.isStockTracked ? product.stockQuantity : Infinity;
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
