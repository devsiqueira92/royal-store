import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { CardBrandIconComponent } from '@app/features/payment-method/components/card-brand-icon/card-brand-icon.component';
import { CardBrand } from '@app/features/payment-method/interfaces/payment-method.interface';
import { CARD_BRAND_LABELS } from '@app/features/payment-method/utils/payment-method-form.util';
import { paymentMethodIcon } from '../../interfaces/payment-method-option.const';
import { SalePaymentDetails } from '../../interfaces/sale-details.interface';

/** How the sale was settled: method, card brand and installments of each line. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-sale-payments',
  imports: [CurrencyPipe, TranslatePipe, CardBrandIconComponent],
  templateUrl: './sale-payments.component.html',
  styleUrl: './sale-payments.component.scss',
})
export class SalePaymentsComponent {
  readonly payments = input.required<SalePaymentDetails[]>();

  protected readonly brandLabels: Partial<Record<CardBrand, string>> = CARD_BRAND_LABELS;
  protected readonly icon = paymentMethodIcon;
}
