import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { SkeletonModule } from 'primeng/skeleton';
import { TopProduct } from '../../interfaces/sales-dashboard.interface';

/** The month's best sellers by revenue, with a share bar relative to the leader. Presentational. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-dashboard-top-products',
  imports: [CurrencyPipe, DecimalPipe, TranslatePipe, SkeletonModule],
  template: `
    <section class="panel" aria-labelledby="top-products-title">
      <header class="panel__head">
        <div>
          <h2 id="top-products-title" class="panel__title">{{ 'dashboard.topProducts.title' | translate }}</h2>
          <p class="panel__subtitle">{{ 'dashboard.topProducts.subtitle' | translate }}</p>
        </div>
      </header>

      @if (!products()) {
        <p-skeleton width="100%" height="12rem" />
      } @else if (!rows().length) {
        <p class="panel__empty">{{ 'dashboard.empty' | translate }}</p>
      } @else {
        <ol class="list">
          @for (row of rows(); track row.productId; let i = $index) {
            <li class="list__row" [style.--i]="i">
              <span class="list__rank" aria-hidden="true">{{ i + 1 }}</span>
              <span class="list__body">
                <span class="list__name">{{ row.name }}</span>
                <span class="list__meter" aria-hidden="true">
                  <span class="list__fill" [style.width.%]="row.barPercentage"></span>
                </span>
              </span>
              <span class="list__figures">
                <strong>{{ row.revenue | currency }}</strong>
                <span>{{ 'dashboard.topProducts.units' | translate: { count: (row.quantity | number: '1.0-2') } }}</span>
              </span>
            </li>
          }
        </ol>
      }
    </section>
  `,
  styleUrl: './dashboard-top-products.component.scss',
})
export class DashboardTopProductsComponent {
  readonly products = input<readonly TopProduct[] | null>(null);

  protected readonly rows = computed(() => {
    const products = this.products() ?? [];
    const max = Math.max(1, ...products.map(p => p.revenue));
    return products.map(p => ({ ...p, barPercentage: (p.revenue / max) * 100 }));
  });
}
