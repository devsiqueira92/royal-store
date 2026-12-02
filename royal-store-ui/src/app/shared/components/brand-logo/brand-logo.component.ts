import { ChangeDetectionStrategy, Component, viewChild } from '@angular/core';
import { wordmark } from '@root/src/assets/animated/geometry.mjs';
import { BrandMarkComponent } from '../brand-mark/brand-mark.component';

/** Lockup values from assets/animated/build.mjs (`horizontal`). */
const WORD_X = 280;
const WORD_SCALE = 0.72;
const WORD = wordmark([WORD_X, 128 - 36, WORD_SCALE]);
const LOGO_WIDTH = Math.ceil(WORD_X + wordmark().width * WORD_SCALE + 32);
const SYMBOL_SIZE = 256;

/**
 * Horizontal Axius Store logo (same lockup as assets/icons/horizontal-*.svg)
 * with the animated "Giro" symbol. The symbol plays when the logo appears and
 * again on hover. Colours follow the light/dark theme.
 *
 * Size it with `height` on the host; the width follows the lockup ratio.
 */
@Component({
  selector: 'app-brand-logo',
  imports: [BrandMarkComponent],
  templateUrl: './brand-logo.component.html',
  styleUrl: './brand-logo.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    role: 'img',
    'aria-label': 'Axius Store',
    '(mouseenter)': 'mark().replay()',
  },
})
export class BrandLogoComponent {
  protected readonly mark = viewChild.required(BrandMarkComponent);

  protected readonly bold = WORD.bold;
  protected readonly light = WORD.light;
  /** The wordmark svg shows only the part of the lockup right of the symbol. */
  protected readonly wordViewBox = `${SYMBOL_SIZE} 0 ${LOGO_WIDTH - SYMBOL_SIZE} ${SYMBOL_SIZE}`;
  protected readonly wordRatio = `${LOGO_WIDTH - SYMBOL_SIZE} / ${SYMBOL_SIZE}`;
}
