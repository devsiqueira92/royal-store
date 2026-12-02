import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { PlayInViewDirective } from '../../directives/play-in-view.directive';
import { formatBrlCents } from '../../utils/landing-price.util';

/** Sale added by the POS animation; the dashboard picks it up. */
const NEW_SALE = 109.7;
const REVENUE_BEFORE = 2486.4;
const SALES_BEFORE = 37;

const BASELINE = 360;
const BAR_W = 20;
const BAR_STEP = 32;
const BAR_X0 = 96;
/** Sales by hour, 8h to 17h; the last hour receives the new sale. */
const BAR_HEIGHTS = [40, 62, 88, 70, 104, 126, 96, 140, 118, 84];
const NEW_SALE_HEIGHT = 38;

/** Payment mix (pathLength 100): PIX, card, cash. */
const MIX = [
  { key: 'landing.anim.pix', share: 52, tone: 1 },
  { key: 'landing.anim.card', share: 33, tone: 2 },
  { key: 'landing.anim.cash', share: 15, tone: 3 },
];

/**
 * Looping SVG of the sales dashboard (9 s): charts draw in, the sale from the
 * POS arrives, KPIs and the current-hour bar update, a low-stock alert shows.
 * Base styles are the updated state, shown as-is under reduced motion.
 */
@Component({
  selector: 'app-dashboard-usage-animation',
  imports: [TranslatePipe],
  hostDirectives: [PlayInViewDirective],
  templateUrl: './dashboard-usage-animation.component.html',
  styleUrl: './dashboard-usage-animation.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DashboardUsageAnimationComponent {
  readonly lang = input.required<string>();
  readonly label = input.required<string>();

  protected readonly baseline = BASELINE;
  protected readonly barW = BAR_W;

  protected readonly bars = BAR_HEIGHTS.map((h, i) => ({
    x: BAR_X0 + i * BAR_STEP,
    y: BASELINE - h,
    h,
    hour: `${8 + i}h`,
  }));

  protected readonly newBar = (() => {
    const last = this.bars[this.bars.length - 1];
    return { x: last.x, y: last.y - NEW_SALE_HEIGHT, h: NEW_SALE_HEIGHT };
  })();

  protected readonly mix = (() => {
    let start = 0;
    return MIX.map(m => {
      const seg = { ...m, offset: -start };
      start += m.share;
      return seg;
    });
  })();

  protected readonly kpis = computed(() => {
    const lang = this.lang();
    const revenueAfter = REVENUE_BEFORE + NEW_SALE;
    const salesAfter = SALES_BEFORE + 1;
    return [
      {
        key: 'landing.anim.revenue',
        x: 72,
        before: formatBrlCents(REVENUE_BEFORE, lang),
        after: formatBrlCents(revenueAfter, lang),
      },
      { key: 'landing.anim.sales', x: 256, before: `${SALES_BEFORE}`, after: `${salesAfter}` },
      {
        key: 'landing.anim.ticket',
        x: 440,
        before: formatBrlCents(REVENUE_BEFORE / SALES_BEFORE, lang),
        after: formatBrlCents(revenueAfter / salesAfter, lang),
      },
    ];
  });

  protected readonly newSale = computed(() => `+ ${formatBrlCents(NEW_SALE, this.lang())}`);
}
