import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { SelectButtonModule } from 'primeng/selectbutton';
import { TooltipModule } from 'primeng/tooltip';
import { uniqueId } from '@app/shared/utils/unique-id.util';
import {
  CardBrand,
  FeePeriod,
  FeeValueType,
  PaymentFeeDraft,
  PaymentFeeType,
} from '../../interfaces/payment-method.interface';
import { FeeIssue, hasPeriod } from '../../utils/payment-method-form.util';
import { CardBrandIconComponent } from '../card-brand-icon/card-brand-icon.component';

export interface FeeOption<T> {
  value: T;
  label: string;
}

/** One fee of the payment method form. Presentational: every change is emitted, nothing is kept. */
@Component({
  selector: 'app-payment-fee-row',
  imports: [
    FormsModule,
    TranslatePipe,
    ButtonModule,
    CardBrandIconComponent,
    InputNumberModule,
    InputTextModule,
    SelectModule,
    SelectButtonModule,
    TooltipModule,
  ],
  templateUrl: './payment-fee-row.component.html',
  styleUrl: './payment-fee-row.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PaymentFeeRowComponent {
  readonly fee = input.required<PaymentFeeDraft>();
  readonly issue = input<FeeIssue | null>(null);
  /** Brands only exist on card methods. */
  readonly showBrand = input(false);
  readonly typeOptions = input.required<FeeOption<PaymentFeeType>[]>();
  readonly brandOptions = input.required<FeeOption<CardBrand>[]>();
  readonly periodOptions = input.required<FeeOption<FeePeriod>[]>();
  readonly maxInstallments = input.required<number>();

  readonly changed = output<Partial<PaymentFeeDraft>>();
  readonly duplicated = output<void>();
  readonly removed = output<void>();

  protected readonly uid = uniqueId('fee');
  protected readonly valueTypes: FeeOption<FeeValueType>[] = [
    { value: 'percentage', label: '%' },
    { value: 'fixed', label: 'R$' },
  ];

  protected readonly showPeriod = computed(() => hasPeriod(this.fee().type));

  /** 1x up to the maximum, plus the fee's own count when the maximum was lowered past it. */
  protected readonly installmentOptions = computed<FeeOption<number>[]>(() => {
    const counts = Array.from({ length: this.maxInstallments() }, (_, index) => index + 1);
    const own = this.fee().installments;
    return (own !== null && own > counts.length ? [...counts, own] : counts).map(value => ({
      value,
      label: `${value}x`,
    }));
  });
}
