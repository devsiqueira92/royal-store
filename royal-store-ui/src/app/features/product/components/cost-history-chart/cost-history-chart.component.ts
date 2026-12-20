import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { CostHistoryPoint } from '../../interfaces/stock-movement.interface';

/** viewBox units: x runs 0–1000 (percent × 10), y 0–HEIGHT; the SVG stretches to the plot. */
const WIDTH = 1000;
const HEIGHT = 160;
/** Horizontal margin, in percent, so the first and last markers are not cut. */
const EDGE = 4;
const GRID_STEPS = 3;

interface PlottedPoint {
  readonly point: CostHistoryPoint;
  readonly left: number;
  readonly averageTop: number;
  /** Only purchase entries mark the price paid. */
  readonly unitCostTop: number | null;
}

/**
 * The average cost as a step line — it holds until the next purchase moves it — with a dot for the
 * unit cost of each purchase. Events are evenly spaced (one per purchase), not on a time scale.
 * Hover / arrow keys show an event's figures; a hidden table carries them for screen readers.
 * Presentational.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-cost-history-chart',
  imports: [CurrencyPipe, DatePipe, DecimalPipe, TranslatePipe],
  templateUrl: './cost-history-chart.component.html',
  styleUrl: './cost-history-chart.component.scss',
})
export class CostHistoryChartComponent {
  readonly points = input.required<readonly CostHistoryPoint[]>();

  protected readonly width = WIDTH;
  protected readonly height = HEIGHT;
  protected readonly hovered = signal<number | null>(null);

  /** Padded around the costs shown, so a small move still reads as a move. */
  private readonly domain = computed(() => {
    const values = this.points().flatMap(p => [
      p.averageCostBefore,
      p.averageCostAfter,
      ...(p.kind === 'purchase-entry' ? [p.unitCost] : []),
    ]);
    const min = Math.min(...values);
    const max = Math.max(...values);
    const pad = max > min ? (max - min) * 0.15 : Math.max(max * 0.1, 1);
    return { low: Math.max(0, min - pad), high: max + pad };
  });

  protected readonly plotted = computed<PlottedPoint[]>(() => {
    const points = this.points();
    return points.map((point, i) => ({
      point,
      left: this.xPercent(i, points.length),
      averageTop: this.yPercent(point.averageCostAfter),
      unitCostTop: point.kind === 'purchase-entry' ? this.yPercent(point.unitCost) : null,
    }));
  });

  /** Gridlines top → bottom with their cost. */
  protected readonly gridLines = computed(() => {
    const { low, high } = this.domain();
    return Array.from({ length: GRID_STEPS + 1 }, (_, i) => {
      const ratio = i / GRID_STEPS;
      return { top: ratio * 100, value: high - (high - low) * ratio };
    });
  });

  /** Starts at the average before the first event, steps at each event, runs to the right edge. */
  protected readonly averagePath = computed(() => {
    const plotted = this.plotted();
    if (!plotted.length) {
      return '';
    }
    const y = (top: number) => ((top / 100) * HEIGHT).toFixed(1);
    const x = (left: number) => (left * 10).toFixed(1);
    let path = `M${x(0)},${y(this.yPercent(plotted[0].point.averageCostBefore))}`;
    for (const p of plotted) {
      path += ` H${x(p.left)} V${y(p.averageTop)}`;
    }
    return `${path} H${WIDTH}`;
  });

  protected readonly active = computed(() => {
    const index = this.hovered();
    const plotted = index === null ? null : this.plotted()[index];
    if (!plotted) {
      return null;
    }
    return { ...plotted, align: plotted.left > 70 ? 'end' : plotted.left < 30 ? 'start' : 'center' };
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

  private xPercent(index: number, count: number): number {
    return count > 1 ? EDGE + (index / (count - 1)) * (100 - 2 * EDGE) : 50;
  }

  private yPercent(value: number): number {
    const { low, high } = this.domain();
    return (1 - (value - low) / (high - low)) * 100;
  }
}
