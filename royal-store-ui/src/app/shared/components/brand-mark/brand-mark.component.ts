import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { MAIN, SMALL, poly } from '@root/src/assets/animated/geometry.mjs';
import { brandFrame } from './brand-mark.animation';

const DURATION_MS = 1800;

/**
 * Axius Store "Giro" symbol (assets/animated/geometry.mjs).
 * Plays the Ξ → house animation when it first enters the viewport;
 * `replay()` runs it again on demand.
 * Roof colour: `--brand-roof` (fallback Esmeralda Profunda); walls: currentColor.
 */
@Component({
  selector: 'app-brand-mark',
  templateUrl: './brand-mark.component.html',
  styleUrl: './brand-mark.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { 'aria-hidden': 'true' },
})
export class BrandMarkComponent {
  /** Small cut: use at <= 32px. */
  readonly small = input(false);
  readonly animated = input(true);
  /** The mark is complete: the animation ended, or there was none to play. */
  readonly finished = output<void>();

  private readonly progress = signal(0);
  private readonly frame = computed(() =>
    brandFrame(this.small() ? SMALL : MAIN, this.progress()),
  );

  protected readonly roofPath = computed(() => poly(this.frame().roof));
  protected readonly wallsPath = computed(() =>
    this.frame().walls.map(wall => poly(wall)).join(''),
  );
  protected readonly lit = computed(() => this.frame().lit);

  private rafId = 0;
  private readonly reducedMotion =
    typeof window !== 'undefined' &&
    typeof window.matchMedia === 'function' &&
    window.matchMedia('(prefers-reduced-motion: reduce)').matches;

  constructor() {
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    let observer: IntersectionObserver | undefined;

    afterNextRender(() => {
      if (!this.animated() || this.reducedMotion || typeof IntersectionObserver === 'undefined') {
        this.progress.set(1);
        this.finished.emit();
        return;
      }

      observer = new IntersectionObserver(
        entries => {
          if (entries.some(entry => entry.isIntersecting)) {
            observer?.disconnect();
            this.replay();
          }
        },
        { threshold: 0.6 },
      );
      observer.observe(host);
    });

    inject(DestroyRef).onDestroy(() => {
      observer?.disconnect();
      cancelAnimationFrame(this.rafId);
    });
  }

  /**
   * Plays the animation from the start. Ignored while a run is in progress,
   * so repeated triggers (hover in/out) never restart it mid-way.
   */
  replay(): void {
    if (this.reducedMotion || this.rafId) {
      return;
    }

    const start = performance.now();
    const tick = (now: number): void => {
      const t = Math.min((now - start) / DURATION_MS, 1);
      this.progress.set(t);
      this.rafId = t < 1 ? requestAnimationFrame(tick) : 0;
      if (t === 1) {
        this.finished.emit();
      }
    };
    this.rafId = requestAnimationFrame(tick);
  }
}
