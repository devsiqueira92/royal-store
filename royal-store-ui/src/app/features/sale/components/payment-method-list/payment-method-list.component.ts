import {
  ChangeDetectionStrategy,
  Component,
  input,
  output,
} from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { SelectablePaymentMethod } from '../../interfaces/payment-method-option.const';

@Component({
  selector: 'app-payment-method-list',
  imports: [TranslatePipe],
  templateUrl: './payment-method-list.component.html',
  styleUrl: './payment-method-list.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PaymentMethodListComponent {
  methods = input.required<SelectablePaymentMethod[]>();
  selected = input<string | null>(null);
  /** Accessible name of the radio group, owned by the section heading around it. */
  labelledBy = input<string | null>(null);
  /** Most installments the store accepts, shown on the credit card tile. */
  maxInstallments = input<number>(12);

  methodSelected = output<string>();
}
