import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, inject, input } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { SkeletonModule } from 'primeng/skeleton';
import { FormLayoutComponent } from '@app/shared/components/layouts/form-layout/form-layout.component';
import { StockMovementFacade } from '../../facade/stock-movement.facade';
import { Product } from '../../interfaces/product.interface';
import { CostHistoryChartComponent } from '../cost-history-chart/cost-history-chart.component';

/**
 * How the product's average cost moved with each purchase (074 phase 4), inside the product form.
 * Loads per product; the chart below is presentational.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-product-cost-history',
  imports: [CurrencyPipe, TranslatePipe, ButtonModule, SkeletonModule, FormLayoutComponent, CostHistoryChartComponent],
  template: `
    <app-form-layout
      title="product.costHistory.title"
      headerDetails="product.costHistory.hint"
      icon="pi-chart-line"
      [collapsedPanel]="true"
    >
      @if (history(); as h) {
        <p class="cost-history__current">
          {{ 'product.costHistory.current' | translate }}
          <strong>{{ h.averageCost | currency: 'BRL' : 'symbol' : '1.2-4' }}</strong>
        </p>
        @if (h.points.length) {
          <app-cost-history-chart [points]="h.points" />
        } @else {
          <p class="cost-history__note">{{ 'product.costHistory.empty' | translate }}</p>
        }
      } @else if (error()) {
        <p class="cost-history__note">
          {{ 'product.costHistory.loadError' | translate }}
          <p-button [label]="'product.stock.retry' | translate" icon="pi pi-refresh" size="small" [text]="true" (onClick)="reload()" />
        </p>
      } @else {
        <p-skeleton width="100%" height="12rem" />
      }
    </app-form-layout>
  `,
  styles: `
    :host {
      display: block;
    }

    .cost-history__current {
      margin: 0 0 0.75rem;
      font-size: 0.875rem;
      color: var(--p-text-muted-color);

      strong {
        margin-left: 0.25rem;
        color: var(--p-text-color);
        font-variant-numeric: tabular-nums;
      }
    }

    .cost-history__note {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      margin: 0;
      font-size: 0.8125rem;
      color: var(--p-text-muted-color);
    }
  `,
})
export class ProductCostHistoryComponent {
  private readonly facade = inject(StockMovementFacade);

  readonly product = input.required<Product>();

  private readonly productId = computed(() => this.product().id);
  /** Refetches when a saved edit changed the cost, not on every reload of the product. */
  private readonly loadKey = computed(
    () => ({ id: this.productId(), cost: this.product().baseCostPrice ?? null }),
    { equal: (a, b) => a.id === b.id && a.cost === b.cost },
  );
  private readonly loaded = toSignal(this.facade.costHistory$, { initialValue: null });

  /** Only the history of the product shown. */
  protected readonly history = computed(() => {
    const history = this.loaded();
    return history?.productId === this.productId() ? history : null;
  });
  protected readonly error = toSignal(this.facade.costHistoryError$, { initialValue: null });

  constructor() {
    effect(() => this.facade.loadCostHistory(this.loadKey().id));
  }

  protected reload(): void {
    this.facade.loadCostHistory(this.productId());
  }
}
