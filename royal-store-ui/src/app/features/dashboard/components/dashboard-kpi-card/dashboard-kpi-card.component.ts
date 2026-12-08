import { DecimalPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { SkeletonModule } from 'primeng/skeleton';
import { countUpFrame, digitsOf, easeOutCubic } from '../../utils/count-up.util';
import { Delta } from '../../utils/dashboard.util';

const COUNT_UP_MS = 650;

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

  /** The value as drawn: counts up to `value()` on load and on every change. */
  protected readonly shownValue = signal<string | null>(null);

  private frame = 0;

  constructor() {
    effect(() => {
      const target = this.value();
      untracked(() => this.countTo(target));
    });
    inject(DestroyRef).onDestroy(() => cancelAnimationFrame(this.frame));
  }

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

  /** Zero or one path, for a keyed `@for` that redraws the line when it changes. */
  protected readonly sparkPaths = computed(() => {
    const path = this.sparkPath();
    return path ? [path] : [];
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

  /** Counts from what is shown now (zero at first) to `target`; instant under reduced motion. */
  private countTo(target: string | null): void {
    cancelAnimationFrame(this.frame);
    const reduced = matchMedia('(prefers-reduced-motion: reduce)').matches;
    if (target === null || reduced) {
      this.shownValue.set(target);
      return;
    }
    const shown = this.shownValue();
    const from = shown === null ? 0 : digitsOf(shown);
    const start = performance.now();
    const step = (now: number): void => {
      const progress = Math.min(1, (now - start) / COUNT_UP_MS);
      this.shownValue.set(countUpFrame(target, from, easeOutCubic(progress)));
      if (progress < 1) {
        this.frame = requestAnimationFrame(step);
      }
    };
    step(start);
  }
}
