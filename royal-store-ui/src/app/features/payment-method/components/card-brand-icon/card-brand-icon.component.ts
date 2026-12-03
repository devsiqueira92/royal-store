import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { CardBrand } from '../../interfaces/payment-method.interface';

/** Brands without artwork in `assets/icons/cards` show the generic card. */
const WITHOUT_ICON: ReadonlySet<CardBrand> = new Set<CardBrand>(['aura', 'other']);

/** Card brand logo, always next to the brand's name: decorative. Null is the generic card. */
@Component({
  selector: 'app-card-brand-icon',
  template: `<img [src]="src()" alt="" [attr.width]="width()" [attr.height]="height()" />`,
  styles: `
    :host,
    img {
      display: block;
      flex-shrink: 0;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CardBrandIconComponent {
  readonly brand = input.required<CardBrand | null>();
  readonly width = input(24);

  /** The artwork is 38 × 24. */
  protected readonly height = computed(() => Math.round((this.width() * 24) / 38));
  protected readonly src = computed(() => {
    const brand = this.brand();
    return `assets/icons/cards/${brand && !WITHOUT_ICON.has(brand) ? brand : 'generic'}.svg`;
  });
}
