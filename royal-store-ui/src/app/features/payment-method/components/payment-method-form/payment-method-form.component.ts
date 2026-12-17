import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { FloatLabelModule } from 'primeng/floatlabel';
import { InputNumberModule } from 'primeng/inputnumber';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { ButtonComponent } from '@app/shared/components/button/button.component';
import { InputFieldComponent } from '@app/shared/components/form-fields/input-field/input-field.component';
import { SelectFieldComponent } from '@app/shared/components/form-fields/select-field/select-field.component';
import { FormLayoutComponent } from '@app/shared/components/layouts/form-layout/form-layout.component';
import { SwitchComponent } from '@app/shared/components/switch/switch.component';
import { PaymentMethodType, paymentMethodTypeKey } from '@app/shared/enum/payment-method-type.enum';
import { Options } from '@app/shared/interceptors/options.interface';
import { DetailsSidebarService } from '@app/shared/services/details-sidebar.service';
import { FormRevealService } from '@app/shared/services/form-reveal.service';
import { PaymentMethodFacade } from '../../facade/payment-method.facade';
import {
  CardBrand,
  FeePeriod,
  PaymentFee,
  PaymentFeeDraft,
  PaymentFeeType,
  PaymentMethod,
  PaymentMethodFormControls,
  SavePaymentMethodRequest,
} from '../../interfaces/payment-method.interface';
import {
  isTableFee,
  rateGroupIssues,
  RateGroup,
  toAcceptedBrands,
  toRateGroups,
  toTableFees,
} from '../../utils/card-rates.util';
import {
  CARD_BRAND_LABELS,
  CARD_BRANDS,
  FEE_TYPES,
  feeIssues,
  isCardCode,
  isCompleteFee,
  MAX_INSTALLMENTS_LIMIT,
  newFee,
  nextFee,
  normalizeFee,
  normalizeName,
  patchFee,
  toFiscalCode,
} from '../../utils/payment-method-form.util';
import {
  defaultSettlementFor,
  guaranteesSettlement,
  MAX_SETTLEMENT_DAYS,
} from '../../utils/payment-fees.util';
import { BrandRateGroupComponent, RatesPatch } from '../brand-rate-group/brand-rate-group.component';
import { FeeOption, PaymentFeeRowComponent } from '../payment-fee-row/payment-fee-row.component';

/** A fee with an identity for the list, which the API neither needs nor returns. */
type FeeRow = PaymentFeeDraft & { key: number };
type RateGroupRow = RateGroup & { key: number };

const DEBIT_CODE = toFiscalCode(PaymentMethodType.DebitCard);
const CREDIT_CODE = toFiscalCode(PaymentMethodType.CreditCard);
/** Suggested when a new method is a credit card; every other starts at 1x. */
const DEFAULT_CREDIT_INSTALLMENTS = 12;
/** Installments spelled out in the preview of the terms; the rest is "…". */
const PREVIEW_INSTALLMENTS = 4;

const typeOf = (code: string | null): PaymentMethodType | null =>
  code ? (Number.parseInt(code, 10) as PaymentMethodType) : null;

/**
 * Creates or edits a payment method, in the details drawer. The page selects the method (or clears
 * the selection, to create) before opening it, so the form is filled once, here: a later store
 * update, such as toggling the status, never wipes what was typed.
 *
 * On cards, the acquirer's percentages are typed as tables shared by groups of brands (see
 * `RateGroup`), which also say which brands are accepted. Every other fee is a row of its own.
 */
@Component({
  selector: 'app-payment-method-form',
  imports: [
    ReactiveFormsModule,
    TranslatePipe,
    ButtonModule,
    FloatLabelModule,
    InputNumberModule,
    ToggleSwitchModule,
    BrandRateGroupComponent,
    ButtonComponent,
    FormLayoutComponent,
    InputFieldComponent,
    PaymentFeeRowComponent,
    SelectFieldComponent,
    SwitchComponent,
  ],
  providers: [FormRevealService],
  templateUrl: './payment-method-form.component.html',
  styleUrl: './payment-method-form.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PaymentMethodFormComponent {
  private readonly facade = inject(PaymentMethodFacade);
  private readonly sidebar = inject(DetailsSidebarService);
  private readonly translate = inject(TranslateService);
  private readonly reveal = inject(FormRevealService);

  private readonly methods = toSignal(this.facade.paymentMethods$, {
    initialValue: [] as PaymentMethod[],
  });
  private readonly selected = toSignal(this.facade.selectedPaymentMethod$, {
    initialValue: null as PaymentMethod | null,
  });
  protected readonly isLoading = toSignal(this.facade.isLoading$, { initialValue: false });

  /** The method being edited, as it was when the form opened; null while creating. */
  protected readonly editing = this.selected();
  /** Toggled at once through its own endpoint, not part of the submit. */
  protected readonly active = computed(() => this.selected()?.active ?? false);

  protected readonly formGroup = this.buildFormGroup();
  protected readonly maxInstallmentsLimit = MAX_INSTALLMENTS_LIMIT;

  private readonly paymentType = toSignal(this.formGroup.controls.paymentType.valueChanges, {
    initialValue: this.formGroup.controls.paymentType.value,
  });
  private readonly installments = toSignal(this.formGroup.controls.maxInstallments.valueChanges, {
    initialValue: this.formGroup.controls.maxInstallments.value,
  });

  protected readonly isCard = computed(() => isCardCode(this.paymentType()));
  protected readonly isDebit = computed(() => this.paymentType() === DEBIT_CODE);
  protected readonly maxInstallments = computed(() => this.installments() ?? 1);
  protected readonly maxSettlementDays = MAX_SETTLEMENT_DAYS;

  private readonly settlementDays = toSignal(this.formGroup.controls.settlementDays.valueChanges, {
    initialValue: this.formGroup.controls.settlementDays.value,
  });
  private readonly settlementInterval = toSignal(this.formGroup.controls.settlementIntervalDays.valueChanges, {
    initialValue: this.formGroup.controls.settlementIntervalDays.value,
  });

  /** "D+30, D+60, D+90…": when each installment of the most installments is received. */
  protected readonly settlementPreview = computed(() => {
    const first = this.settlementDays() ?? 0;
    const interval = this.settlementInterval() ?? 0;
    const count = interval > 0 ? this.maxInstallments() : 1;
    const days = Array.from({ length: Math.min(count, PREVIEW_INSTALLMENTS) }, (_, k) => `D+${first + k * interval}`);
    return days.join(', ') + (count > PREVIEW_INSTALLMENTS ? '…' : '');
  });
  /** Nothing is left to receive when it all comes in on the day of the sale. */
  protected readonly isDeferred = computed(
    () => (this.settlementDays() ?? 0) > 0 || ((this.settlementInterval() ?? 0) > 0 && this.maxInstallments() > 1),
  );
  protected readonly isGuaranteed = computed(() => guaranteesSettlement(typeOf(this.paymentType())));

  private nextKey = 0;

  // -- acquirer rates, by group of brands (cards only) ---------------------------

  protected readonly rateGroups = signal<RateGroupRow[]>(
    toRateGroups(this.savedTableFees(), this.editing?.acceptedBrands ?? []).map(group => this.toRow(group)),
  );
  protected readonly groupIssues = computed(() => rateGroupIssues(this.rateGroups(), this.maxInstallments()));
  private readonly acceptedBrands = computed(() => (this.isCard() ? toAcceptedBrands(this.rateGroups()) : []));
  private readonly tableFees = computed(() =>
    this.isCard() ? toTableFees(this.rateGroups(), this.maxInstallments()) : [],
  );

  // -- other fees --------------------------------------------------------------

  protected readonly feeRows = signal<FeeRow[]>(
    (this.editing?.fees ?? []).filter(fee => !this.savedTableFees().includes(fee)).map(fee => this.toRow(fee)),
  );

  private readonly normalizedFees = computed(() => this.feeRows().map(fee => normalizeFee(fee, this.isCard())));
  /** Checked together with the table, so a row cannot repeat one of its rates. */
  private readonly issues = computed(() => {
    const table = this.tableFees();
    return feeIssues([...table, ...this.normalizedFees()], this.maxInstallments(), this.acceptedBrands()).slice(
      table.length,
    );
  });

  private readonly submitted = signal(false);
  /** A row still without a value is not accused of anything until the user tries to save. */
  protected readonly visibleIssues = computed(() => {
    const rows = this.feeRows();
    return this.issues().map((issue, index) => (this.submitted() || rows[index].value !== null ? issue : null));
  });
  protected readonly hasFeeIssues = computed(
    () =>
      this.visibleIssues().some(issue => issue !== null) ||
      (this.isCard() && this.groupIssues().some(issue => issue !== null)),
  );

  // -- options -----------------------------------------------------------------

  protected readonly typeOptions = this.buildTypeOptions();
  protected readonly brandOptions: FeeOption<CardBrand>[] = CARD_BRANDS.map(value => ({
    value,
    label: value === 'other' ? this.translate.instant('paymentMethod.brandOther') : CARD_BRAND_LABELS[value],
  }));
  protected readonly feeTypeOptions: FeeOption<PaymentFeeType>[] = FEE_TYPES.map(value => ({
    value,
    label: this.translate.instant(`paymentMethod.fees.type.${value}`),
  }));
  protected readonly periodOptions: FeeOption<FeePeriod>[] = (['daily', 'monthly'] as const).map(value => ({
    value,
    label: this.translate.instant(`paymentMethod.fees.period.${value}`),
  }));
  /** Each group chooses among its own brands and the ones still free: a brand is in one group only. */
  protected readonly groupBrandOptions = computed(() => {
    const groups = this.rateGroups();
    return groups.map(group =>
      this.brandOptions.filter(({ value }) => groups.every(other => other === group || !other.brands.includes(value))),
    );
  });
  /** A fee picks among the accepted brands, plus any already in use that stopped being accepted. */
  protected readonly feeBrandOptions = computed(() => {
    const accepted = this.acceptedBrands();
    const used = new Set(this.feeRows().map(fee => fee.brand));
    return accepted.length
      ? this.brandOptions.filter(({ value }) => accepted.includes(value) || used.has(value))
      : this.brandOptions;
  });

  constructor() {
    // Closed only once the API accepted the change; on failure the drawer stays open with the input.
    this.facade.saved$.pipe(takeUntilDestroyed()).subscribe(() => this.onClose());
    this.facade.saveFailed$.pipe(takeUntilDestroyed()).subscribe(code => this.showRefusal(code));

    // A new credit card starts with the usual 12x, so its whole table is there to fill.
    // And with the type's usual terms (D+30 for a credit card), until they are typed.
    const { paymentType, maxInstallments, settlementDays, settlementIntervalDays } = this.formGroup.controls;
    paymentType.valueChanges.pipe(takeUntilDestroyed()).subscribe(code => {
      if (!this.editing && maxInstallments.pristine) {
        maxInstallments.setValue(code === CREDIT_CODE ? DEFAULT_CREDIT_INSTALLMENTS : 1);
      }
      if (!this.editing && settlementDays.pristine && settlementIntervalDays.pristine) {
        const terms = defaultSettlementFor(typeOf(code));
        settlementDays.setValue(terms.settlementDays);
        settlementIntervalDays.setValue(terms.settlementIntervalDays);
      }
    });
  }

  protected onClose(): void {
    this.facade.clearSelectedPaymentMethod();
    this.sidebar.closeDrawer();
  }

  protected onActiveChange(active: boolean): void {
    if (!this.editing || active === this.active()) {
      return;
    }

    if (active) {
      this.facade.activate(this.editing.id);
    } else {
      this.facade.deactivate(this.editing.id);
    }
  }

  protected addGroup(): void {
    this.rateGroups.update(groups => [...groups, this.toRow({ brands: [], rates: {} })]);
  }

  /** Same rates, no brands yet: for a group that differs in a few counts. */
  protected duplicateGroup(key: number): void {
    this.rateGroups.update(groups =>
      groups.flatMap(group => (group.key === key ? [group, this.toRow({ ...group, brands: [] })] : [group])),
    );
  }

  protected removeGroup(key: number): void {
    this.rateGroups.update(groups => groups.filter(group => group.key !== key));
  }

  protected toggleBrand(key: number, brand: CardBrand): void {
    this.changeGroup(key, ({ brands }) => ({
      brands: brands.includes(brand) ? brands.filter(item => item !== brand) : [...brands, brand],
    }));
  }

  protected changeRates(key: number, patch: RatesPatch): void {
    this.changeGroup(key, ({ rates }) => ({
      rates: Object.fromEntries(
        Object.entries<number | null>({ ...rates, ...patch }).filter(
          (entry): entry is [string, number] => entry[1] !== null,
        ),
      ),
    }));
  }

  protected addFee(): void {
    this.feeRows.update(rows => [...rows, this.toRow(newFee(this.isCard()))]);
  }

  protected changeFee(key: number, patch: Partial<PaymentFeeDraft>): void {
    this.feeRows.update(rows => rows.map(row => (row.key === key ? patchFee(row, patch) : row)));
  }

  /** The copy goes right below its original. */
  protected duplicateFee(key: number): void {
    this.feeRows.update(rows =>
      rows.flatMap(row => (row.key === key ? [row, this.toRow(nextFee(row, this.maxInstallments()))] : [row])),
    );
  }

  protected removeFee(key: number): void {
    this.feeRows.update(rows => rows.filter(row => row.key !== key));
  }

  protected onSubmit(): void {
    if (this.isLoading()) {
      return;
    }

    this.submitted.set(true);
    // Refused for the fees, which may have been lowered since: the API checks them again.
    this.formGroup.controls.passFeesToCustomer.updateValueAndValidity();
    const { name, paymentType, maxInstallments, discount, passFeesToCustomer, settlementDays, settlementIntervalDays } =
      this.formGroup.getRawValue();

    if (this.formGroup.invalid || !paymentType || !maxInstallments || this.hasFeeIssues()) {
      this.formGroup.markAllAsTouched();
      this.reveal.reveal();
      return;
    }

    const request: SavePaymentMethodRequest = {
      name: name.trim(),
      paymentType,
      maxInstallments,
      acceptedBrands: this.acceptedBrands(),
      fees: [...this.tableFees(), ...this.normalizedFees().filter(isCompleteFee)],
      passFeesToCustomer,
      discount: discount ?? 0,
      settlementDays: settlementDays ?? 0,
      settlementIntervalDays: settlementIntervalDays ?? 0,
    };

    if (this.editing) {
      this.facade.update(this.editing.id, request);
    } else {
      this.facade.create(request);
    }
  }

  private toRow<T extends object>(value: T): T & { key: number } {
    return { ...value, key: this.nextKey++ };
  }

  private changeGroup(key: number, change: (group: RateGroup) => Partial<RateGroup>): void {
    this.rateGroups.update(groups =>
      groups.map(group => (group.key === key ? { ...group, ...change(group) } : group)),
    );
  }

  /** The saved fees the tables take over; none outside cards, which have no tables. */
  private savedTableFees(): PaymentFee[] {
    return this.editing && isCardCode(this.editing.paymentType) ? this.editing.fees.filter(isTableFee) : [];
  }

  /** Points at the field the API refused; the interceptor already showed its message. */
  private showRefusal(code: string | null): void {
    const { name, paymentType, passFeesToCustomer } = this.formGroup.controls;
    if (code === 'payment.passed_fees_too_high') {
      passFeesToCustomer.setErrors({ passedFeesTooHigh: true });
    } else if (code === 'payment.name_taken') {
      name.setErrors({ nameTaken: true });
      name.markAsTouched();
    } else if (code === 'payment.type_in_use') {
      paymentType.setErrors({ paymentTypeInUse: true });
      paymentType.markAsTouched();
    }
  }

  /** "03 · Cartão de crédito". Cashback belongs to the loyalty program: kept, never added again. */
  private buildTypeOptions(): Options[] {
    return Object.values(PaymentMethodType)
      .filter((type): type is PaymentMethodType => typeof type === 'number')
      .filter(type => type !== PaymentMethodType.CashbackOrLoyalty || this.editing?.paymentMethod === type)
      .map(type => {
        const code = toFiscalCode(type);
        return { code, description: `${code} · ${this.translate.instant(paymentMethodTypeKey(type))}` };
      });
  }

  private buildFormGroup(): FormGroup<PaymentMethodFormControls> {
    const method = this.editing;

    return new FormGroup<PaymentMethodFormControls>({
      name: new FormControl(method?.name ?? '', {
        nonNullable: true,
        validators: [Validators.required, Validators.maxLength(100), control => this.validateName(control)],
      }),
      paymentType: new FormControl(method?.paymentType ?? null, Validators.required),
      maxInstallments: new FormControl(method?.maxInstallments ?? 1, [
        Validators.required,
        Validators.min(1),
        Validators.max(MAX_INSTALLMENTS_LIMIT),
      ]),
      discount: new FormControl(method?.discount ?? 0, [Validators.min(0), Validators.max(100)]),
      passFeesToCustomer: new FormControl(method?.passFeesToCustomer ?? false, { nonNullable: true }),
      settlementDays: new FormControl(method?.settlementDays ?? 0, [
        Validators.min(0),
        Validators.max(MAX_SETTLEMENT_DAYS),
      ]),
      settlementIntervalDays: new FormControl(method?.settlementIntervalDays ?? 0, [
        Validators.min(0),
        Validators.max(MAX_SETTLEMENT_DAYS),
      ]),
    });
  }

  /** Not blank, and not the name of another method of the store. */
  private validateName(control: AbstractControl<string>): ValidationErrors | null {
    const name = normalizeName(control.value ?? '');
    if (!name) {
      return { required: true };
    }
    return this.methods().some(method => method.id !== this.editing?.id && normalizeName(method.name) === name)
      ? { nameTaken: true }
      : null;
  }
}
