import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { SkeletonModule } from 'primeng/skeleton';
import { CategoryBreakdown } from '../../interfaces/sales-dashboard.interface';
import { Delta, deltaOf } from '../../utils/dashboard.util';

const MAX_ROWS = 8;

interface CategoryRow {
  readonly key: string;
  /** Null → "Others" / "Uncategorized", labelled from i18n. */
  readonly name: string | null;
  readonly kind: 'category' | 'uncategorized' | 'others';
  readonly revenue: number;
  readonly compareRevenue: number;
  readonly items: number;
  readonly share: number;
  readonly barPercentage: number;
  readonly markerPercentage: number;
  readonly delta: Delta;
}

/**
 * Revenue per product category: one bar per category for the month (single hue — magnitude, not
 * identity) with a tick where the comparison month landed, plus units sold and the change.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-dashboard-category-breakdown',
  imports: [CurrencyPipe, DecimalPipe, TranslatePipe, SkeletonModule],
  templateUrl: './dashboard-category-breakdown.component.html',
  styleUrl: './dashboard-category-breakdown.component.scss',
})
export class DashboardCategoryBreakdownComponent {
  readonly categories = input<readonly CategoryBreakdown[] | null>(null);
  readonly monthLabel = input<string>('');
  readonly compareLabel = input<string>('');

  protected readonly rows = computed<CategoryRow[]>(() => {
    const all = this.categories() ?? [];
    const visible = all.length > MAX_ROWS ? all.slice(0, MAX_ROWS - 1) : all;
    const folded = all.slice(visible.length);

    const entries = visible.map(c => ({
      key: c.categoryId ?? 'uncategorized',
      name: c.categoryId ? c.name : null,
      kind: (c.categoryId ? 'category' : 'uncategorized') as CategoryRow['kind'],
      revenue: c.revenue,
      compareRevenue: c.compareRevenue,
      items: c.itemsSold,
      share: c.sharePercentage,
    }));

    if (folded.length) {
      entries.push({
        key: 'others',
        name: null,
        kind: 'others',
        revenue: folded.reduce((s, c) => s + c.revenue, 0),
        compareRevenue: folded.reduce((s, c) => s + c.compareRevenue, 0),
        items: folded.reduce((s, c) => s + c.itemsSold, 0),
        share: folded.reduce((s, c) => s + c.sharePercentage, 0),
      });
    }

    const max = Math.max(1, ...entries.map(e => Math.max(e.revenue, e.compareRevenue)));

    return entries.map(e => ({
      ...e,
      barPercentage: (e.revenue / max) * 100,
      markerPercentage: (e.compareRevenue / max) * 100,
      delta: deltaOf(e.revenue, e.compareRevenue),
    }));
  });
}
