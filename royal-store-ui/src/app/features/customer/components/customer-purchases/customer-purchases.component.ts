import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { SkeletonModule } from 'primeng/skeleton';
import { PaymentMethodTypePipe } from '@app/shared/pipes/payment-method-type.pipe';
import { CustomerPurchaseRow } from '../../interfaces/customer-purchase.interface';

/**
 * Latest purchases of one customer, as a list of cards: the panel is a narrow drawer, where four table columns
 * squeeze the products and payments. Each card opens the sale. Presentational: rows come from
 * `selectRecentPurchaseRows`.
 */
@Component({
  selector: 'app-customer-purchases',
  imports: [CurrencyPipe, DatePipe, RouterLink, TranslatePipe, SkeletonModule, PaymentMethodTypePipe],
  templateUrl: './customer-purchases.component.html',
  styleUrl: './customer-purchases.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CustomerPurchasesComponent {
  purchases = input<CustomerPurchaseRow[]>([]);
  isLoading = input<boolean>(false);

  protected readonly skeletonRows = [1, 2, 3] as const;
}
