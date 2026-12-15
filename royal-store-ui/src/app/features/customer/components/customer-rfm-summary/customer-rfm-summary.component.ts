import {
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
} from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { TranslatePipe } from '@ngx-translate/core';
import { SkeletonModule } from 'primeng/skeleton';
import {
  CustomerRfm,
  RfmScoreView,
} from '../../interfaces/customer-purchase.interface';
import { RFM_SEGMENT_ICONS } from '../../utils/rfm-segment.util';

/** RFM summary of one customer. Presentational: data comes from the customer selectors. */
@Component({
  selector: 'app-customer-rfm-summary',
  imports: [CurrencyPipe, DatePipe, TranslatePipe, SkeletonModule],
  templateUrl: './customer-rfm-summary.component.html',
  styleUrl: './customer-rfm-summary.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CustomerRfmSummaryComponent {
  rfm = input<CustomerRfm | null>(null);
  scores = input<RfmScoreView[]>([]);
  isLoading = input<boolean>(false);

  protected readonly dots = [1, 2, 3, 4, 5] as const;

  protected readonly segmentIcon = computed(() => {
    const segment = this.rfm()?.segment;
    return segment ? RFM_SEGMENT_ICONS[segment] : null;
  });

  /** "today" / "1 day ago" / "N days ago". */
  protected readonly daysAgoKey = computed(() => {
    const days = this.rfm()?.daysSinceLastPurchase;
    if (days == null) return null;
    if (days === 0) return 'customer.purchases.daysAgo.zero';
    return days === 1
      ? 'customer.purchases.daysAgo.one'
      : 'customer.purchases.daysAgo.other';
  });
}
