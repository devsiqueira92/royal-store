import { ChangeDetectionStrategy, Component, computed, effect, inject, input, OnDestroy, signal } from '@angular/core';
import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { DetailsSidebarService } from '@app/shared/services/details-sidebar.service';
import { FormLayoutComponent } from '@app/shared/components/layouts/form-layout/form-layout.component';
import { ProductFacade } from '../../facade/product.facade';
import { StockMovementFacade } from '../../facade/stock-movement.facade';
import { Product, ProductVariant } from '../../interfaces/product.interface';
import {
  PRODUCT_FORM_REASON,
  StockAdjustment,
  StockMovement,
  StockMovementType,
} from '../../interfaces/stock-movement.interface';
import { AdjustableVariant, StockAdjustmentFormComponent } from '../stock-adjustment-form/stock-adjustment-form.component';

type MovementSeverity = 'success' | 'danger' | 'info' | 'warn' | 'secondary';

const TYPE_SEVERITY: Record<StockMovementType, MovementSeverity> = {
  'opening-balance': 'secondary',
  'purchase-entry': 'success',
  'purchase-cancellation': 'danger',
  'sale-exit': 'info',
  adjustment: 'warn',
};

/** Size / color / option, else the product's name: the API's `ProductVariant.BuildLabel`. */
const variantLabel = (variant: ProductVariant, product: Product): string =>
  [variant.size, variant.color, variant.optionName].filter(part => !!part?.trim()).join(' / ') || product.name;

/**
 * A product's stock history (074 US5) and the manual adjustment with a reason (US4), inside the product form.
 * Every entry, exit and correction is listed with the cost it carried and the average it left.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-product-stock-movements',
  imports: [
    CurrencyPipe,
    DatePipe,
    DecimalPipe,
    TranslatePipe,
    ButtonModule,
    TableModule,
    TagModule,
    FormLayoutComponent,
    StockAdjustmentFormComponent,
  ],
  templateUrl: './product-stock-movements.component.html',
  styleUrl: './product-stock-movements.component.scss',
})
export class ProductStockMovementsComponent implements OnDestroy {
  private readonly facade = inject(StockMovementFacade);
  private readonly productFacade = inject(ProductFacade);
  private readonly sidebar = inject(DetailsSidebarService);
  private readonly router = inject(Router);

  readonly product = input.required<Product>();

  protected readonly movements = toSignal(this.facade.movements$, { initialValue: [] as StockMovement[] });
  protected readonly isLoading = toSignal(this.facade.isLoading$, { initialValue: false });
  protected readonly isLoadingMore = toSignal(this.facade.isLoadingMore$, { initialValue: false });
  protected readonly hasMore = toSignal(this.facade.hasMore$, { initialValue: false });
  protected readonly loadMoreFailed = toSignal(this.facade.loadMoreFailed$, { initialValue: false });
  protected readonly isAdjusting = toSignal(this.facade.isAdjusting$, { initialValue: false });

  protected severityOf(type: StockMovementType): MovementSeverity {
    return TYPE_SEVERITY[type];
  }
  protected readonly productFormReason = PRODUCT_FORM_REASON;

  /** Bumped after each accepted adjustment, so the form empties. */
  protected readonly resetKey = signal(0);

  protected readonly adjustableVariants = computed<AdjustableVariant[]>(() => {
    const product = this.product();
    return product.variants.map(variant => ({
      id: variant.id,
      label: variantLabel(variant, product),
      stockQuantity: variant.stockQuantity ?? 0,
    }));
  });

  private readonly productId = computed(() => this.product().id);

  constructor() {
    // Once per product: a reload of the same product (after an adjustment) keeps its id.
    effect(() => this.facade.load(this.productId()));

    this.facade.adjusted$.pipe(takeUntilDestroyed()).subscribe(() => this.resetKey.update(key => key + 1));
  }

  ngOnDestroy(): void {
    this.facade.clear();
  }

  protected onAdjust(adjustment: StockAdjustment): void {
    this.facade.adjust(this.productId(), adjustment);
  }

  protected onLoadMore(): void {
    this.facade.loadMore();
  }

  /** Leaves the product drawer for the purchase or sale behind a movement. */
  protected openSource(movement: StockMovement): void {
    if (!movement.sourceId) {
      return;
    }
    const target =
      movement.type === 'sale-exit' ? ['/sales/history', movement.sourceId] : ['/purchases', movement.sourceId];
    this.productFacade.clearSelectedProduct();
    this.sidebar.closeDrawer();
    this.router.navigate(target);
  }
}
