import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { TranslatePipe } from '@ngx-translate/core';
import { SkeletonModule } from 'primeng/skeleton';
import { ProductFacade } from '../../facade/product.facade';
import { StockStatus } from '../../interfaces/product.interface';

const compactCurrencyFormatter = new Intl.NumberFormat('pt-BR', {
  style: 'currency',
  currency: 'BRL',
  notation: 'compact',
  maximumFractionDigits: 1,
});

const currencyFormatter = new Intl.NumberFormat('pt-BR', {
  style: 'currency',
  currency: 'BRL',
});

/** Units can be fractional (kg, m), so up to two decimals. */
const quantityFormatter = new Intl.NumberFormat('pt-BR', {
  maximumFractionDigits: 2,
});

const percentFormatter = new Intl.NumberFormat('pt-BR', {
  style: 'percent',
  maximumFractionDigits: 1,
});

interface StatusFilter {
  status: StockStatus;
  labelKey: string;
  icon: string;
  tone: 'success' | 'low' | 'partial' | 'danger';
}

/** Order and look of the status filters; the color is never the only cue (icon + label). */
const STATUS_FILTERS: readonly StatusFilter[] = [
  { status: 'inStock', labelKey: 'product.status.inStock', icon: 'pi-check-circle', tone: 'success' },
  { status: 'lowStock', labelKey: 'product.status.lowStock', icon: 'pi-exclamation-triangle', tone: 'low' },
  { status: 'partialStock', labelKey: 'product.status.partialStock', icon: 'pi-minus-circle', tone: 'partial' },
  { status: 'outOfStock', labelKey: 'product.status.outOfStock', icon: 'pi-times-circle', tone: 'danger' },
];

@Component({
  selector: 'app-product-stats',
  imports: [TranslatePipe, SkeletonModule],
  templateUrl: './product-stats.component.html',
  styleUrl: './product-stats.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProductStatsComponent {
  private readonly productFacade = inject(ProductFacade);

  protected readonly activeStatus = this.productFacade.stockStatusFilter;
  protected readonly stagnantActive = this.productFacade.stagnantFilter;
  protected readonly statusFilters = STATUS_FILTERS;

  private readonly summary = toSignal(this.productFacade.summary$, {
    initialValue: null,
  });

  /** No summary yet: skeletons instead of zeros that look like real figures. */
  protected readonly isLoading = computed(() => this.summary() === null);

  protected readonly metrics = computed(() => {
    const summary = this.summary();
    const value = summary?.stockValue ?? 0;
    const cost = summary?.stockCost ?? 0;

    return {
      units: quantityFormatter.format(summary?.totalQuantity ?? 0),
      productCount: summary?.result ?? 0,
      value: compactCurrencyFormatter.format(value),
      valueFull: currencyFormatter.format(value),
      cost: compactCurrencyFormatter.format(cost),
      costFull: currencyFormatter.format(cost),
      // Share of the sale value left after cost; meaningless without a sale value.
      grossMargin: value > 0 ? percentFormatter.format((value - cost) / value) : null,
    };
  });

  /** Store-wide counts (category/supplier filters only): the list is paged. */
  protected readonly statusCounts = computed<Record<StockStatus, number>>(() => {
    const summary = this.summary();
    return {
      inStock: summary?.inStockCount ?? 0,
      lowStock: summary?.lowStockCount ?? 0,
      partialStock: summary?.partialStockCount ?? 0,
      outOfStock: summary?.outOfStockCount ?? 0,
    };
  });

  protected readonly stagnantCount = computed(
    () => this.summary()?.stagnantCount ?? 0,
  );

  protected toggleStatus(status: StockStatus): void {
    this.productFacade.setStockStatusFilter(status);
  }

  protected toggleStagnant(): void {
    this.productFacade.toggleStagnantFilter();
  }
}
