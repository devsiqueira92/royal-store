import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { BillingCycle, LandingPriceView, LandingPricing } from '../../models/landing.model';
import { RevealOnScrollDirective } from '../../directives/reveal-on-scroll.directive';
import { LandingSectionHeadComponent } from '../landing-section-head/landing-section-head.component';
import { formatBrl } from '../../utils/landing-price.util';

/**
 * Modular pricing: one base subscription card plus the add-on list.
 * The cycle switch is a two-button group with `aria-pressed`.
 */
@Component({
  selector: 'app-landing-pricing',
  imports: [RouterLink, TranslatePipe, RevealOnScrollDirective, LandingSectionHeadComponent],
  templateUrl: './landing-pricing.component.html',
  styleUrl: './landing-pricing.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LandingPricingComponent {
  readonly sectionId = input.required<string>();
  readonly pricing = input.required<LandingPricing>();
  readonly billingCycle = input.required<BillingCycle>();
  /** Base price for the selected cycle, already formatted. */
  readonly price = input.required<LandingPriceView>();
  readonly lang = input.required<string>();

  readonly billingCycleChange = output<BillingCycle>();

  protected readonly addons = computed(() =>
    this.pricing().addons.map(addon => ({
      ...addon,
      priceText: addon.monthlyPrice === null ? null : formatBrl(addon.monthlyPrice, this.lang()),
    })),
  );
}
