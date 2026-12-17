import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  effect,
  inject,
  input,
  output,
  untracked,
} from '@angular/core';
import { toSignal, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { map, startWith } from 'rxjs';
import { CardBrand } from '@app/features/payment-method/interfaces/payment-method.interface';
import { feeTermsFor } from '@app/features/payment-method/utils/payment-fees.util';
import {
  PaymentDetails,
  PaymentForm,
  PaymentState,
} from '../../interfaces/payment.interface';
import {
  SelectablePaymentMethod,
  toSelectableOptions,
} from '../../interfaces/payment-method-option.const';
import { isCashShort } from '../../interfaces/cash-change.util';
import { PaymentMethodFacade } from '@app/features/payment-method/facade/payment-method.facade';
import { PaymentMethodListComponent } from '../payment-method-list/payment-method-list.component';
import { CardPaymentFormComponent } from '../card-payment-form/card-payment-form.component';
import { CashPaymentFormComponent } from '../cash-payment-form/cash-payment-form.component';

@Component({
  selector: 'app-payment-panel',
  imports: [
    ReactiveFormsModule,
    PaymentMethodListComponent,
    CardPaymentFormComponent,
    CashPaymentFormComponent,
  ],
  templateUrl: './payment-panel.component.html',
  styleUrl: './payment-panel.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PaymentPanelComponent implements OnInit {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly paymentMethodFacade = inject(PaymentMethodFacade);

  /** What will be charged, fees passed on to the customer included. */
  total = input<number>(0);
  /** The same before those fees, which change with the installments chosen. */
  due = input<number>(0);
  /** Accessible name of the method picker, owned by the section heading around it. */
  labelledBy = input<string | null>(null);

  paymentChange = output<PaymentState>();

  protected readonly form: PaymentForm = this.fb.group({
    method: this.fb.control<string | null>(null, Validators.required),
    card: this.fb.group({
      flag: this.fb.control<CardBrand | null>(null, Validators.required),
      installments: this.fb.control<number>(1, Validators.required),
    }),
    // Optional — an exact payment needs no typing — but never less than what is due.
    cashReceived: this.fb.control<number | null>(null, (control: AbstractControl) =>
      this.validateCashReceived(control),
    ),
  });

  /** Every active catalog method, in picker order. */
  protected readonly methods = toSignal(
    this.paymentMethodFacade.activePaymentMethods$.pipe(
      map(toSelectableOptions),
    ),
    { initialValue: [] as SelectablePaymentMethod[] },
  );

  protected readonly method = toSignal(
    this.form.controls.method.valueChanges.pipe(startWith(null)),
    { initialValue: null as string | null },
  );

  protected readonly selectedOption = computed(
    () => this.methods().find(option => option.id === this.method()) ?? null,
  );

  constructor() {
    // The total moves with the chosen method's discount and the cashback toggle, so what was
    // typed is checked again against the new amount due.
    effect(() => {
      this.total();
      this.form.controls.cashReceived.updateValueAndValidity();
    });

    // The catalog is reloaded when the checkout opens: if the chosen method's configuration came
    // back different, what was already picked is brought within it.
    effect(() => {
      this.selectedOption();
      untracked(() => {
        this.syncControls();
        this.paymentChange.emit(this.snapshot());
      });
    });
  }

  ngOnInit(): void {
    this.paymentMethodFacade.loadPaymentMethods();

    this.form.controls.method.valueChanges
      .pipe(startWith(null), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.syncControls());

    this.form.events
      .pipe(startWith(null), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.paymentChange.emit(this.snapshot()));
  }

  /** Terms belong to the method: another one starts again at 1x. */
  protected selectMethod(id: string): void {
    if (id !== this.form.controls.method.value) {
      this.form.controls.card.controls.installments.setValue(1, { emitEvent: false });
    }
    this.form.controls.method.setValue(id);
  }

  /** Fits the controls to the chosen method's configuration. */
  private syncControls(): void {
    const option = this.selectedOption();
    const { card, cashReceived } = this.form.controls;
    const options = { emitEvent: false };

    if (option?.isCash) {
      cashReceived.enable(options);
    } else {
      cashReceived.reset(null, options);
      cashReceived.disable(options);
    }

    const { flag, installments } = card.controls;
    const brands = option?.brands ?? [];
    if (brands.length) {
      flag.enable(options);
      if (!flag.value || !brands.includes(flag.value)) {
        // A single accepted brand leaves nothing to choose. Emits, for the brand tiles to follow.
        flag.reset(brands.length === 1 ? brands[0] : null);
      }
    } else {
      flag.reset(null, options);
      flag.disable(options);
    }

    const maxInstallments = option?.maxInstallments ?? 1;
    installments.setValue(Math.min(installments.value, maxInstallments), options);
    if (maxInstallments > 1) {
      installments.enable(options);
    } else {
      installments.disable(options);
    }
  }

  private snapshot(): PaymentState {
    const { method, card, cashReceived } = this.form.getRawValue();
    const option = this.selectedOption();

    const details: PaymentDetails = {
      methodId: method,
      fiscalType: option?.fiscalType ?? 0,
      discountRate: option ? option.discount / 100 : 0,
      passedFees: feeTermsFor(option?.passedFees ?? [], card.flag, card.installments, option?.settlement),
      card: option?.cardType
        ? {
            flag: card.flag,
            type: option.cardType,
            installments: card.installments,
          }
        : card.installments > 1
          ? { flag: null, type: null, installments: card.installments }
          : null,
      cashReceived: option?.isCash ? cashReceived : null,
    };

    return { valid: this.form.valid, details };
  }

  private validateCashReceived(control: AbstractControl): ValidationErrors | null {
    return isCashShort(control.value as number | null, this.total())
      ? { cashShort: true }
      : null;
  }
}
