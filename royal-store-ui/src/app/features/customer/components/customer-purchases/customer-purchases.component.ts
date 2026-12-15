import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { TranslatePipe } from '@ngx-translate/core';
import { TableModule } from 'primeng/table';
import { PaymentMethodTypePipe } from '@app/shared/pipes/payment-method-type.pipe';
import { CustomerPurchaseRow } from '../../interfaces/customer-purchase.interface';

/** Latest purchases of one customer. Presentational: rows come from `selectRecentPurchaseRows`. */
@Component({
  selector: 'app-customer-purchases',
  imports: [CurrencyPipe, DatePipe, TranslatePipe, TableModule, PaymentMethodTypePipe],
  templateUrl: './customer-purchases.component.html',
  styleUrl: './customer-purchases.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CustomerPurchasesComponent {
  purchases = input<CustomerPurchaseRow[]>([]);
  isLoading = input<boolean>(false);
}
