import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { BrandMarkComponent } from '@app-shared/components/brand-mark/brand-mark.component';

interface HeroModule {
  readonly id: string;
  readonly icon: string;
  readonly labelKey: string;
  /** Chip centre on the 400 × 400 board. */
  readonly x: number;
  readonly y: number;
  /** Connector from the chip to the core, same board units. */
  readonly path: string;
}

const CORE = 200;

const connector = (x: number, y: number): string => {
  const bend = x < CORE ? x + 70 : x - 70;
  return `M${x} ${y} C ${bend} ${y}, ${CORE} ${y < CORE ? y + 50 : y - 50}, ${CORE} ${CORE}`;
};

const module = (id: string, icon: string, x: number, y: number): HeroModule => ({
  id,
  icon,
  x,
  y,
  labelKey: `landing.hero.modules.${id}`,
  path: connector(x, y),
});

/**
 * Hero illustration, plain SVG + CSS:
 *   1. the "Giro" symbol forms in the core tile (BrandMarkComponent);
 *   2. module chips appear and their connectors draw toward the core;
 *   3. dots travel along the connectors (data reaching the core);
 *   4. two notification cards float in.
 * Decorative: the whole figure is one `role="img"` with a text alternative.
 */
@Component({
  selector: 'app-landing-hero-visual',
  imports: [TranslatePipe, BrandMarkComponent],
  templateUrl: './landing-hero-visual.component.html',
  styleUrl: './landing-hero-visual.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LandingHeroVisualComponent {
  protected readonly modules: readonly HeroModule[] = [
    module('pos', 'pi pi-shopping-cart', 78, 92),
    module('inventory', 'pi pi-box', 322, 92),
    module('customers', 'pi pi-users', 78, 308),
    module('dashboard', 'pi pi-chart-bar', 322, 308),
  ];
}
