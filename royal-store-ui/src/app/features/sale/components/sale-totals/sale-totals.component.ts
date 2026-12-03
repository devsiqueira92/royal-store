import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { SaleDetails } from '../../interfaces/sale-details.interface';

/** Everything that comes off the subtotal, in the order it is listed. */
const DEDUCTIONS = [
  'discountAmount',
  'loyaltyDiscountApplied',
  'paymentDiscountApplied',
  'cashbackApplied',
] as const;

export type SaleTotals = Pick<
  SaleDetails,
  'subtotal' | 'paymentSurcharge' | 'taxAmount' | 'totalAmount' | (typeof DEDUCTIONS)[number]
>;

/** From the subtotal to what the customer paid, listing only what the sale really had. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-sale-totals',
  imports: [CurrencyPipe, TranslatePipe],
  templateUrl: './sale-totals.component.html',
  styleUrl: './sale-totals.component.scss',
})
export class SaleTotalsComponent {
  readonly totals = input.required<SaleTotals>();

  protected readonly deductions = computed(() =>
    DEDUCTIONS.map(key => ({ key, amount: this.totals()[key] })).filter(({ amount }) => amount > 0),
  );
}
