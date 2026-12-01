import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { SkeletonModule } from 'primeng/skeleton';
import { DailyRevenuePoint } from '../../interfaces/sales-dashboard.interface';
import { compactNumber, niceCeiling } from '../../utils/dashboard.util';

const WIDTH = 600;
const HEIGHT = 200;
const GRID_STEPS = 4;
const X_TICKS = [1, 8, 15, 22, 29];

interface ChartPoint {
  readonly day: number;
  readonly daily: number | null;
  readonly cumulative: number | null;
  readonly compareDaily: number | null;
  readonly compareCumulative: number | null;
}

/**
 * Running (cumulative) revenue of the month against the comparison month, day by day — answers
 * "are we ahead of last month at this point?" at a glance, which daily bars are too noisy to show.
 * Both series are BRL on one shared axis. Hover / arrow keys move a crosshair with the day's values.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-dashboard-revenue-chart',
  imports: [CurrencyPipe, TranslatePipe, SkeletonModule],
  templateUrl: './dashboard-revenue-chart.component.html',
  styleUrl: './dashboard-revenue-chart.component.scss',
})
export class DashboardRevenueChartComponent {
  readonly daily = input<readonly DailyRevenuePoint[] | null>(null);
  readonly monthLabel = input<string>('');
  readonly compareLabel = input<string>('');
  readonly loading = input<boolean>(false);

  protected readonly width = WIDTH;
  protected readonly height = HEIGHT;
  protected readonly hovered = signal<number | null>(null);

  protected readonly points = computed<ChartPoint[]>(() => {
    let running = 0;
    let compareRunning = 0;

    return (this.daily() ?? []).map(point => {
      if (point.revenue !== null) {
        running += point.revenue;
      }
      if (point.compareRevenue !== null) {
        compareRunning += point.compareRevenue;
      }
      return {
        day: point.day,
        daily: point.revenue,
        cumulative: point.revenue === null ? null : running,
        compareDaily: point.compareRevenue,
        compareCumulative: point.compareRevenue === null ? null : compareRunning,
      };
    });
  });

  protected readonly isEmpty = computed(() =>
    this.points().every(p => !p.cumulative && !p.compareCumulative),
  );

  protected readonly max = computed(() =>
    niceCeiling(Math.max(0, ...this.points().map(p => Math.max(p.cumulative ?? 0, p.compareCumulative ?? 0)))),
  );

  /** Gridlines top → bottom, with their value labels (axis ticks are compact; tooltips are exact). */
  protected readonly gridLines = computed(() =>
    Array.from({ length: GRID_STEPS + 1 }, (_, i) => {
      const ratio = i / GRID_STEPS;
      return { top: ratio * 100, label: compactNumber(this.max() * (1 - ratio)) };
    }),
  );

  protected readonly xTicks = computed(() => {
    const count = this.points().length;
    return X_TICKS.filter(day => day <= count).map(day => ({ day, left: this.xPercent(day - 1) }));
  });

  protected readonly currentPath = computed(() => this.path(p => p.cumulative));
  protected readonly comparePath = computed(() => this.path(p => p.compareCumulative));
  protected readonly currentArea = computed(() => {
    const drawn = this.points().filter(p => p.cumulative !== null);
    if (drawn.length < 2) {
      return null;
    }
    const lastX = this.x(drawn[drawn.length - 1].day - 1);
    return `${this.currentPath()} L${lastX},${HEIGHT} L0,${HEIGHT} Z`;
  });

  /** Direct label at the end of the month's line — the one number worth reading off the chart. */
  protected readonly endLabel = computed(() => {
    const drawn = this.points().filter(p => p.cumulative !== null);
    const last = drawn[drawn.length - 1];
    if (!last || !last.cumulative) {
      return null;
    }
    return {
      left: this.xPercent(last.day - 1),
      top: this.yPercent(last.cumulative),
      label: compactNumber(last.cumulative),
    };
  });

  protected readonly active = computed(() => {
    const index = this.hovered();
    const point = index === null ? null : this.points()[index];
    if (!point) {
      return null;
    }
    const left = this.xPercent(index!);
    return {
      point,
      left,
      align: left > 70 ? 'end' : left < 30 ? 'start' : 'center',
      currentTop: point.cumulative === null ? null : this.yPercent(point.cumulative),
      compareTop: point.compareCumulative === null ? null : this.yPercent(point.compareCumulative),
    };
  });

  protected onKeydown(event: KeyboardEvent): void {
    const count = this.points().length;
    if (!count) {
      return;
    }
    const current = this.hovered() ?? -1;
    const next =
      event.key === 'ArrowRight' ? Math.min(count - 1, current + 1)
      : event.key === 'ArrowLeft' ? Math.max(0, current < 0 ? count - 1 : current - 1)
      : event.key === 'Home' ? 0
      : event.key === 'End' ? count - 1
      : null;

    if (next !== null) {
      event.preventDefault();
      this.hovered.set(next);
    } else if (event.key === 'Escape') {
      this.hovered.set(null);
    }
  }

  private path(value: (p: ChartPoint) => number | null): string {
    return this.points()
      .filter(p => value(p) !== null)
      .map((p, i) => `${i === 0 ? 'M' : 'L'}${this.x(p.day - 1).toFixed(1)},${this.y(value(p)!).toFixed(1)}`)
      .join(' ');
  }

  private x(index: number): number {
    const count = this.points().length;
    return count > 1 ? (index / (count - 1)) * WIDTH : 0;
  }

  private y(value: number): number {
    return HEIGHT - (value / this.max()) * HEIGHT;
  }

  private xPercent(index: number): number {
    return (this.x(index) / WIDTH) * 100;
  }

  private yPercent(value: number): number {
    return (this.y(value) / HEIGHT) * 100;
  }
}
