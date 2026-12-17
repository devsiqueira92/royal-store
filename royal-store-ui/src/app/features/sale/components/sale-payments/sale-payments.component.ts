import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { CardBrandIconComponent } from '@app/features/payment-method/components/card-brand-icon/card-brand-icon.component';
import { CardBrand } from '@app/features/payment-method/interfaces/payment-method.interface';
import { CARD_BRAND_LABELS } from '@app/features/payment-method/utils/payment-method-form.util';
import { paymentMethodIcon } from '../../interfaces/payment-method-option.const';
import { SalePaymentDetails, SaleReceivable } from '../../interfaces/sale-details.interface';

/** Today in the browser's calendar, as the API writes dates. */
const today = (): string => {
  const now = new Date();
  return [now.getFullYear(), now.getMonth() + 1, now.getDate()].map(n => String(n).padStart(2, '0')).join('-');
};

/** How the sale was settled: method, card brand and installments of each line, and when each is received. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-sale-payments',
  imports: [CurrencyPipe, DatePipe, TranslatePipe, CardBrandIconComponent],
  templateUrl: './sale-payments.component.html',
  styleUrl: './sale-payments.component.scss',
})
export class SalePaymentsComponent {
  readonly payments = input.required<SalePaymentDetails[]>();

  protected readonly brandLabels: Partial<Record<CardBrand, string>> = CARD_BRAND_LABELS;
  protected readonly icon = paymentMethodIcon;
  private readonly today = today();

  /** Translation key of where the installment stands; overdue is a pending one past its date. */
  protected statusKey(receivable: SaleReceivable): string {
    const status = receivable.status === 'pending' && receivable.dueDate < this.today ? 'overdue' : receivable.status;
    return `sale.details.receivables.status.${status}`;
  }
}
