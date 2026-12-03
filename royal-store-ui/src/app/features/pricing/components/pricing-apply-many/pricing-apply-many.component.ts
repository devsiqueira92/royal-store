import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { SkeletonModule } from 'primeng/skeleton';
import { PriceList } from '@app/features/price-list/interfaces/price-list.interface';
import { SignedPercentPipe } from '@app/shared/pipes/signed-percent.pipe';
import { PricingRow } from '../../interfaces/pricing.interface';
import { pricesByList } from '../../utils/list-prices.util';

/**
 * Confirms the suggested prices of several products at once: what changes on each product, and which price
 * lists would sell any of them at a loss. Presentational: the page saves.
 */
@Component({
  selector: 'app-pricing-apply-many',
  imports: [CurrencyPipe, TranslatePipe, ButtonModule, SkeletonModule, SignedPercentPipe],
  templateUrl: './pricing-apply-many.component.html',
  styleUrl: './pricing-apply-many.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PricingApplyManyComponent {
  /** Rows that can be priced; never empty. */
  readonly rows = input.required<readonly PricingRow[]>();
  readonly priceLists = input.required<readonly PriceList[]>();
  readonly listsLoading = input(false);
  readonly saving = input(false);

  readonly applied = output<void>();
  readonly cancelled = output<void>();

  /** Each list that changes, with how many of the products it would sell below their costs. */
  protected readonly lists = computed(() => {
    const prices = this.rows().map(row => pricesByList(row.result.price, this.priceLists(), row.input));
    return {
      updated: prices[0].updated.map(({ list }, index) => ({
        list,
        losses: prices.filter(({ updated }) => (updated[index].margin ?? 0) < 0).length,
      })),
      untouched: prices[0].untouched,
    };
  });
}
