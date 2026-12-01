import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { SkeletonModule } from 'primeng/skeleton';
import { Delta } from '../../utils/dashboard.util';

/**
 * How a rise should read: `positive` (more is better — revenue), `negative` (more is worse) or
 * `neutral` (just a change — discounts). Colour follows the reading, and always ships with an arrow
 * icon and the signed figure, so it never carries the meaning alone.
 */
export type DeltaPolarity = 'positive' | 'negative' | 'neutral';

/** One headline figure with its change against the comparison month. Presentational. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-dashboard-kpi-card',
  imports: [DecimalPipe, TranslatePipe, SkeletonModule],
  templateUrl: './dashboard-kpi-card.component.html',
  styleUrl: './dashboard-kpi-card.component.scss',
})
export class DashboardKpiCardComponent {
  readonly label = input.required<string>();
  readonly icon = input<string>('');
  /** Already formatted (currency, count…). */
  readonly value = input<string | null>(null);
  readonly delta = input<Delta | null>(null);
  readonly polarity = input<DeltaPolarity>('positive');
  /** e.g. "vs out. de 2026". */
  readonly compareLabel = input<string>('');
  /** Secondary line under the value (e.g. the margin under gross profit). */
  readonly hint = input<string | null>(null);
  /** Single series → no legend; the label names it. */
  readonly sparkline = input<readonly number[] | null>(null);
  readonly loading = input<boolean>(false);

  protected readonly tone = computed(() => {
    const delta = this.delta();
    if (!delta || delta.direction === 'flat' || this.polarity() === 'neutral') {
      return 'neutral';
    }
    const good = (delta.direction === 'up') === (this.polarity() === 'positive');
    return good ? 'good' : 'bad';
  });

  protected readonly arrow = computed(() => {
    switch (this.delta()?.direction) {
      case 'up':
        return 'pi pi-arrow-up-right';
      case 'down':
        return 'pi pi-arrow-down-right';
      default:
        return 'pi pi-minus';
    }
  });

  protected readonly sparkPath = computed(() => {
    const points = this.sparkline();
    if (!points || points.length < 2) {
      return null;
    }
    const max = Math.max(...points, 1);
    return points
      .map((value, index) => {
        const x = (index / (points.length - 1)) * 100;
        const y = 30 - (value / max) * 28;
        return `${index === 0 ? 'M' : 'L'}${x.toFixed(2)},${y.toFixed(2)}`;
      })
      .join(' ');
  });
}
