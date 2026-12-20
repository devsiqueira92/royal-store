import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { SkeletonModule } from 'primeng/skeleton';
import { RankedRow } from '../../interfaces/purchases-dashboard.interface';

/**
 * A ranked money list with a share bar relative to the leader (purchases by supplier, products
 * bought). Presentational: the page translates the texts. Shares the best sellers' look.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-dashboard-ranked-list',
  imports: [CurrencyPipe, SkeletonModule],
  template: `
    <section class="panel" [attr.aria-label]="title()">
      <header class="panel__head">
        <div>
          <h2 class="panel__title">{{ title() }}</h2>
          <p class="panel__subtitle">{{ subtitle() }}</p>
        </div>
      </header>

      @if (!rows()) {
        <p-skeleton width="100%" height="12rem" />
      } @else if (!bars().length) {
        <p class="panel__empty">{{ emptyText() }}</p>
      } @else {
        <ol class="list">
          @for (row of bars(); track row.id; let i = $index) {
            <li class="list__row" [style.--i]="i">
              <span class="list__rank" aria-hidden="true">{{ i + 1 }}</span>
              <span class="list__body">
                <span class="list__name">{{ row.name }}</span>
                <span class="list__meter" aria-hidden="true">
                  <span class="list__fill" [style.width.%]="row.barPercentage"></span>
                </span>
              </span>
              <span class="list__figures">
                <strong>{{ row.value | currency }}</strong>
                <span>{{ row.detail }}</span>
              </span>
            </li>
          }
        </ol>
      }
    </section>
  `,
  styleUrl: '../dashboard-top-products/dashboard-top-products.component.scss',
})
export class DashboardRankedListComponent {
  readonly title = input.required<string>();
  readonly subtitle = input<string>('');
  readonly emptyText = input<string>('');
  /** Null while loading. */
  readonly rows = input<readonly RankedRow[] | null>(null);

  protected readonly bars = computed(() => {
    const rows = this.rows() ?? [];
    const max = Math.max(1, ...rows.map(r => r.value));
    return rows.map(r => ({ ...r, barPercentage: (Math.max(0, r.value) / max) * 100 }));
  });
}
