import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { SkeletonModule } from 'primeng/skeleton';
import { PaymentMethod } from '@app/features/payment-method/interfaces/payment-method.interface';
import { FeeTerms } from '@app/features/payment-method/utils/payment-fees.util';
import { paymentMethodIcon } from '@app/features/sale/interfaces/payment-method-option.const';
import { uniqueId } from '@app/shared/utils/unique-id.util';
import { FeeTermsPipe } from '../../pipes/fee-terms.pipe';
import { brandTermsOf, storeTermsOf, usualInstallmentsOf } from '../../utils/payment-cost.util';

export interface UsualInstallments {
  methodId: string;
  count: number;
}

interface FeeRow {
  method: PaymentMethod;
  icon: string;
  installments: number;
  /** The fee in those installments. */
  terms: FeeTerms;
  /** The brands have different fees, so `terms` is their mean. */
  isMean: boolean;
  /** Every count with its fee; the method's whole table, folded into the select. */
  options: { value: number; terms: FeeTerms }[];
}

/**
 * The registered payment methods and the fee of each one in its usual installments. One row per method,
 * whatever its installments. Presentational: the fees are read-only here and every choice is emitted.
 */
@Component({
  selector: 'app-pricing-fees',
  imports: [
    FormsModule,
    RouterLink,
    TranslatePipe,
    ButtonModule,
    SelectModule,
    SkeletonModule,
    FeeTermsPipe,
  ],
  templateUrl: './pricing-fees.component.html',
  styleUrl: './pricing-fees.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PricingFeesComponent {
  readonly methods = input.required<readonly PaymentMethod[]>();
  /** Usual installments by method id. */
  readonly usual = input.required<Readonly<Record<string, number>>>();
  /** What enters the price with the fees above. */
  readonly average = input.required<FeeTerms>();
  readonly loading = input(false);
  readonly failed = input(false);

  readonly usualChanged = output<UsualInstallments>();
  readonly retried = output<void>();

  protected readonly uid = uniqueId('fees');

  protected readonly rows = computed<FeeRow[]>(() => {
    const usual = this.usual();
    return this.methods().map(method => {
      const terms = storeTermsOf(method);
      const installments = usualInstallmentsOf(method, usual);
      return {
        method,
        icon: paymentMethodIcon(method.paymentMethod),
        installments,
        terms: terms[installments - 1],
        isMean: brandTermsOf(method).length > 1,
        options: terms.map((item, index) => ({ value: index + 1, terms: item })),
      };
    });
  });
}
