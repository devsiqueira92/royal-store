import { ChangeDetectionStrategy, Component, DestroyRef, inject, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { concat, map, Observable, take, tap, timer } from 'rxjs';
import { BrandMarkComponent } from '@app/shared/components/brand-mark/brand-mark.component';
import { wordmarkLetters } from '@root/src/assets/animated/geometry.mjs';

/** Same lockup as assets/icons/horizontal-*.svg: the word starts at 280 on the symbol's 256 grid. */
const LETTERS = wordmarkLetters([280, 128 - 36, 0.72]);
const WORD_LEFT = 256;
const WORD_WIDTH = Math.ceil(LETTERS[LETTERS.length - 1].end + 24) - WORD_LEFT;

const HOLD_MS = 250;
const SLIDE_MS = 650;
const LETTER_MS = 95;
const REST_MS = 450;

type Stage = 'mark' | 'slide' | 'typing' | 'done';

/**
 * Opening of the launch page: the Axius symbol turns into the store icon (`app-brand-mark`), the icon slides to the
 * left and the name is typed beside it. `finished` comes at the end; at once under `prefers-reduced-motion`.
 */
@Component({
  selector: 'app-launch-intro',
  imports: [BrandMarkComponent],
  templateUrl: './launch-intro.component.html',
  styleUrl: './launch-intro.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    role: 'img',
    'aria-label': 'Axius Store',
    '[attr.data-stage]': 'stage()',
  },
})
export class LaunchIntroComponent {
  readonly finished = output<void>();

  protected readonly letters = LETTERS;
  protected readonly viewBox = `${WORD_LEFT} 0 ${WORD_WIDTH} 256`;
  protected readonly wordRatio = WORD_WIDTH / 256;

  protected readonly stage = signal<Stage>('mark');
  protected readonly typed = signal(0);

  private readonly destroyRef = inject(DestroyRef);
  private started = false;

  protected caretX(): number {
    const typed = this.typed();
    return typed ? LETTERS[typed - 1].end + 8 : 280;
  }

  protected onMarkReady(): void {
    if (this.started) {
      return;
    }
    this.started = true;

    if (globalThis.matchMedia?.('(prefers-reduced-motion: reduce)').matches) {
      this.finish();
      return;
    }

    const step = (delay: number, run: () => void): Observable<void> => timer(delay).pipe(map(run));

    concat(
      step(HOLD_MS, () => this.stage.set('slide')),
      step(SLIDE_MS, () => this.stage.set('typing')),
      timer(LETTER_MS, LETTER_MS).pipe(
        take(LETTERS.length),
        tap((index) => this.typed.set(index + 1)),
      ),
      step(REST_MS, () => this.finish()),
    )
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe();
  }

  private finish(): void {
    this.typed.set(LETTERS.length);
    this.stage.set('done');
    this.finished.emit();
  }
}
