import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { SkeletonModule } from 'primeng/skeleton';
import { HourlySalesPoint } from '../../interfaces/sales-dashboard.interface';

/** Shown when the month has no sales yet, so the axis still reads as a business day. */
const DEFAULT_OPEN = 8;
const DEFAULT_CLOSE = 20;

interface HourBar {
  readonly hour: number;
  readonly count: number;
  readonly revenue: number;
  readonly heightPercentage: number;
  readonly peak: boolean;
}

/**
 * Sales count per hour of day over the month — staffing and opening-hours decisions. Single series
 * (the title names it), only the peak bar is direct-labelled, every bar has a hover/focus tooltip.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-dashboard-hourly-chart',
  imports: [CurrencyPipe, TranslatePipe, SkeletonModule],
  templateUrl: './dashboard-hourly-chart.component.html',
  styleUrl: './dashboard-hourly-chart.component.scss',
})
export class DashboardHourlyChartComponent {
  readonly hours = input<readonly HourlySalesPoint[] | null>(null);

  protected readonly hovered = signal<number | null>(null);

  /** Trimmed to the hours the store actually sold in (the busy window), never the full 24h. */
  protected readonly bars = computed<HourBar[]>(() => {
    const hours = this.hours() ?? [];
    const withSales = hours.filter(h => h.salesCount > 0);
    const first = withSales.length ? withSales[0].hour : DEFAULT_OPEN;
    const last = withSales.length ? withSales[withSales.length - 1].hour : DEFAULT_CLOSE;
    const window = hours.filter(h => h.hour >= first && h.hour <= last);
    const max = Math.max(1, ...window.map(h => h.salesCount));

    return window.map(h => ({
      hour: h.hour,
      count: h.salesCount,
      revenue: h.revenue,
      heightPercentage: (h.salesCount / max) * 100,
      peak: h.salesCount === max && h.salesCount > 0,
    }));
  });

  protected readonly hasSales = computed(() => this.bars().some(b => b.count > 0));

  /** Ticks thin out on long windows so labels never collide. */
  protected readonly tickEvery = computed(() => (this.bars().length > 14 ? 2 : 1));

  protected readonly active = computed(() => {
    const index = this.hovered();
    const bars = this.bars();
    if (index === null || !bars[index]) {
      return null;
    }
    const left = ((index + 0.5) / bars.length) * 100;
    return { bar: bars[index], left, align: left > 70 ? 'end' : left < 30 ? 'start' : 'center' };
  });
}
