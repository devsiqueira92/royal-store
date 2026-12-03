import { CurrencyPipe, DecimalPipe, LowerCasePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { SaleDetails } from '../../interfaces/sale-details.interface';

/** From what the customer paid to what the store should receive, fee by fee. Follows `SaleTotals`. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-sale-payment-fees',
  imports: [CurrencyPipe, DecimalPipe, LowerCasePipe, TranslatePipe],
  templateUrl: './sale-payment-fees.component.html',
  styleUrl: './sale-payment-fees.component.scss',
})
export class SalePaymentFeesComponent {
  readonly sale = input.required<Pick<SaleDetails, 'paymentFees' | 'estimatedNetAmount'>>();
}
