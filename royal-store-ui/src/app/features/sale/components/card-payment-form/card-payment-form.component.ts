import {
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
} from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { CurrencyPipe } from '@angular/common';
import { ReactiveFormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { SelectModule } from 'primeng/select';
import { map, startWith, switchMap } from 'rxjs';
import { CardBrandIconComponent } from '@app/features/payment-method/components/card-brand-icon/card-brand-icon.component';
import {
  CardBrand,
  PaymentFee,
  SettlementTerms,
} from '@app/features/payment-method/interfaces/payment-method.interface';
import {
  chargeFor,
  feeTermsFor,
  IMMEDIATE_SETTLEMENT,
} from '@app/features/payment-method/utils/payment-fees.util';
import { CARD_BRAND_LABELS } from '@app/features/payment-method/utils/payment-method-form.util';
import { CardPaymentForm } from '../../interfaces/payment.interface';

interface InstallmentOption {
  value: number;
  /** What each installment charges, for the cashier to read back to the customer. */
  amount: number;
  /** The whole charge, shown when the fees make it depend on the installments; null otherwise. */
  total: number | null;
}

/** Brand and installments of a payment, each shown only when the method's configuration asks for it. */
@Component({
  selector: 'app-card-payment-form',
  imports: [CurrencyPipe, ReactiveFormsModule, TranslatePipe, SelectModule, CardBrandIconComponent],
  templateUrl: './card-payment-form.component.html',
  styleUrl: './card-payment-form.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CardPaymentFormComponent {
  form = input.required<CardPaymentForm>();
  /** Brands the method accepts; empty when it is not a card. */
  brands = input<readonly CardBrand[]>([]);
  /** Amount to pay before the fees below. */
  due = input<number>(0);
  /** Fees the customer pays on top; empty when the store pays them. */
  fees = input<readonly PaymentFee[]>([]);
  /** The method's terms, which an anticipation fee depends on. */
  settlement = input<SettlementTerms>(IMMEDIATE_SETTLEMENT);
  /** Most installments the method accepts; with more than one, 1x up to it is offered. */
  maxInstallments = input<number>(1);

  protected readonly brandLabels: Partial<Record<CardBrand, string>> = CARD_BRAND_LABELS;

  private readonly flagControl$ = toObservable(this.form).pipe(
    switchMap(form =>
      form.controls.flag.events.pipe(
        startWith(null),
        map(() => form.controls.flag),
      ),
    ),
  );

  protected readonly selectedFlag = toSignal(
    this.flagControl$.pipe(map(control => control.value)),
    { initialValue: null as CardBrand | null },
  );

  /** What each count charges: with fees passed on, the total itself grows with the installments. */
  protected readonly installmentOptions = computed<InstallmentOption[]>(() =>
    Array.from({ length: this.maxInstallments() }, (_, index) => {
      const count = index + 1;
      const total = chargeFor(this.due(), feeTermsFor(this.fees(), this.selectedFlag(), count, this.settlement()));
      return {
        value: count,
        amount: Math.round((total / count) * 100) / 100,
        total: total > this.due() ? total : null,
      };
    }),
  );

  protected readonly flagInvalid = toSignal(
    this.flagControl$.pipe(map(control => control.touched && control.invalid)),
    { initialValue: false },
  );

  protected selectFlag(flag: CardBrand): void {
    const { flag: control } = this.form().controls;
    control.setValue(flag);
    control.markAsTouched();
  }
}
