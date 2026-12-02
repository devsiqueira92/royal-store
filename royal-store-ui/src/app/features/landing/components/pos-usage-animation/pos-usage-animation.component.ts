import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { PlayInViewDirective } from '../../directives/play-in-view.directive';
import { formatBrlCents } from '../../utils/landing-price.util';

interface PosProduct {
  readonly key: string;
  readonly price: number;
  readonly x: number;
  readonly y: number;
  readonly tint: number;
}

const CARD_W = 116;
const CARD_H = 120;

const PRODUCTS: readonly PosProduct[] = [
  { key: 'landing.anim.p1', price: 49.9, x: 16, y: 120, tint: 1 },
  { key: 'landing.anim.p2', price: 39.9, x: 140, y: 120, tint: 2 },
  { key: 'landing.anim.p3', price: 19.9, x: 264, y: 120, tint: 3 },
  { key: 'landing.anim.p4', price: 189.9, x: 16, y: 250, tint: 4 },
  { key: 'landing.anim.p5', price: 59.9, x: 140, y: 250, tint: 5 },
  { key: 'landing.anim.p6', price: 149.9, x: 264, y: 250, tint: 6 },
];

/** The first three products go into the cart, in order. */
const CART = PRODUCTS.slice(0, 3);

/**
 * Looping SVG of a sale at the point of sale (10 s):
 * three taps add products to the cart, PIX is picked, the sale completes.
 * Timeline lives in the stylesheet; this class only lays out the board.
 * Base styles are the finished state, shown as-is under reduced motion.
 */
@Component({
  selector: 'app-pos-usage-animation',
  imports: [TranslatePipe],
  hostDirectives: [PlayInViewDirective],
  templateUrl: './pos-usage-animation.component.html',
  styleUrl: './pos-usage-animation.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PosUsageAnimationComponent {
  readonly lang = input.required<string>();
  readonly label = input.required<string>();

  protected readonly cardW = CARD_W;
  protected readonly cardH = CARD_H;

  protected readonly products = computed(() =>
    PRODUCTS.map(p => ({ ...p, priceText: formatBrlCents(p.price, this.lang()) })),
  );

  protected readonly cart = computed(() =>
    CART.map((p, i) => ({
      key: p.key,
      y: 80 + i * 32,
      priceText: formatBrlCents(p.price, this.lang()),
    })),
  );

  /** Running total after 0, 1, 2 and 3 items. */
  protected readonly totals = computed(() => {
    let sum = 0;
    const steps = [0, ...CART.map(p => (sum = Math.round((sum + p.price) * 100) / 100))];
    return steps.map(value => formatBrlCents(value, this.lang()));
  });
}
