import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { FloatLabelModule } from 'primeng/floatlabel';
import { InputMaskModule } from 'primeng/inputmask';
import { SkeletonModule } from 'primeng/skeleton';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { InputFieldComponent } from '@app/shared/components/form-fields/input-field/input-field.component';
import { SelectFieldComponent } from '@app/shared/components/form-fields/select-field/select-field.component';
import { FormErrorComponent } from '@app/shared/components/form-fields/form-error/form-error.component';
import { Options } from '@app/shared/interceptors/options.interface';
import { PlainDatePipe } from '@app/shared/pipes/plain-date.pipe';
import {
  AccountBilling,
  BillingDetails,
  BillingDetailsFormControls,
  Invoice,
  InvoiceDocument,
  InvoiceStatus,
  PlanStatus,
} from '../../interfaces/user-account.interface';
import { AccountFacade } from '../../facade/account.facade';
import { AccountActionService } from '../../services/account-action.service';
import { UserAccountMockService } from '../../services/user-account-mock.service';
import {
  digitsValidator,
  focusFirstInvalid,
  stateRegistrationValidator,
} from '../../utils/account-validators';

export interface InvoiceDownload {
  invoice: Invoice;
  document: InvoiceDocument;
}

type TagSeverity = 'success' | 'warn' | 'danger' | 'secondary' | 'info';

const BRAZIL_STATES = [
  'AC', 'AL', 'AP', 'AM', 'BA', 'CE', 'DF', 'ES', 'GO', 'MA', 'MT', 'MS', 'MG', 'PA',
  'PB', 'PR', 'PE', 'PI', 'RJ', 'RN', 'RS', 'RO', 'RR', 'SC', 'SP', 'SE', 'TO',
];

const INVOICE_SEVERITY: Record<InvoiceStatus, TagSeverity> = {
  paid: 'success',
  pending: 'warn',
  cancelled: 'secondary',
};

const PLAN_SEVERITY: Record<PlanStatus, TagSeverity> = {
  active: 'success',
  trialing: 'info',
  pastDue: 'danger',
  cancelled: 'secondary',
};

/**
 * Tab `billing` — fiscal data, invoice address and invoices come from `api/account/*` (NgRx).
 * The plan has no endpoint yet (plans come later) and stays on the mock service.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-account-billing-tab',
  imports: [
    CurrencyPipe,
    ReactiveFormsModule,
    TranslatePipe,
    ButtonModule,
    FloatLabelModule,
    InputMaskModule,
    SkeletonModule,
    TableModule,
    TagModule,
    TooltipModule,
    InputFieldComponent,
    SelectFieldComponent,
    FormErrorComponent,
    PlainDatePipe,
  ],
  providers: [AccountActionService],
  templateUrl: './account-billing-tab.component.html',
  styleUrl: './account-billing-tab.component.scss',
})
export class AccountBillingTabComponent implements OnInit {
  private readonly accountService = inject(UserAccountMockService);
  private readonly facade = inject(AccountFacade);
  private readonly actions = inject(AccountActionService);
  private readonly translate = inject(TranslateService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  /** Plan (mock). Its details/invoices are ignored: those come from the API. */
  private readonly mockBilling = signal<AccountBilling | null>(null);
  private readonly detailsSettled = this.facade.settled('billingDetails');
  private readonly invoicesSettled = this.facade.settled('invoices');

  protected readonly billing = computed<AccountBilling | null>(() => {
    const mock = this.mockBilling();
    if (!mock || !this.detailsSettled() || !this.invoicesSettled()) {
      return null;
    }
    return { ...mock, details: this.facade.billingDetails(), invoices: this.facade.invoices() };
  });
  protected readonly saving = this.facade.pending('saveBilling');

  protected readonly planSeverity = PLAN_SEVERITY;
  protected readonly stateOptions: Options[] = BRAZIL_STATES.map(uf => ({ code: uf, description: uf }));

  protected readonly form = new FormGroup<BillingDetailsFormControls>({
    legalName: new FormControl(null, [Validators.required, Validators.maxLength(150)]),
    cnpj: new FormControl(null, [Validators.required, digitsValidator([14], 'invalidCnpj')]),
    stateRegistration: new FormControl(null, [Validators.required, stateRegistrationValidator]),
    financeEmail: new FormControl(null, [Validators.required, Validators.email]),
    zipCode: new FormControl(null, [Validators.required, digitsValidator([8], 'invalidZipCode')]),
    street: new FormControl(null, [Validators.required, Validators.maxLength(150)]),
    number: new FormControl(null, [Validators.required, Validators.maxLength(10)]),
    complement: new FormControl(null, [Validators.maxLength(60)]),
    district: new FormControl(null, [Validators.required, Validators.maxLength(80)]),
    city: new FormControl(null, [Validators.required, Validators.maxLength(80)]),
    state: new FormControl(null, [Validators.required]),
  });

  constructor() {
    // Only the details feed the form: a plan or invoice refresh must not wipe unsaved edits.
    effect(() => {
      if (this.detailsSettled()) {
        this.populate(this.facade.billingDetails());
      }
    });
  }

  ngOnInit(): void {
    this.facade.loadBilling();
    this.actions.load(this.accountService.getBilling(), billing => this.mockBilling.set(billing));
  }

  protected invoiceSeverityOf(invoice: Invoice): TagSeverity {
    return INVOICE_SEVERITY[invoice.status];
  }

  protected onReset(): void {
    this.populate(this.facade.billingDetails());
  }

  protected onSubmit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      focusFirstInvalid(this.host.nativeElement);
      return;
    }

    const value = this.form.getRawValue();
    const details: BillingDetails = {
      legalName: value.legalName!.trim(),
      cnpj: value.cnpj!,
      stateRegistration: value.stateRegistration!.trim().toUpperCase(),
      financeEmail: value.financeEmail!.trim(),
      address: {
        zipCode: value.zipCode!,
        street: value.street!.trim(),
        number: value.number!.trim(),
        complement: value.complement?.trim() || null,
        district: value.district!.trim(),
        city: value.city!.trim(),
        state: value.state!,
      },
    };

    this.facade.saveBillingDetails(details);
  }

  protected onUpgrade(): void {
    this.actions.toast('upgradeSimulated');
  }

  protected onCancelPlan(): void {
    this.actions.confirm('cancelPlan', () => this.actions.toast('cancelSimulated', 'warn'));
  }

  protected onDownload({ invoice, document }: InvoiceDownload): void {
    this.actions.toast('download', 'success', {
      document: this.translate.instant(`account.billing.invoices.download.${document}`),
      number: invoice.number,
    });
  }

  /** Null = the store never filled its fiscal data in (optional at onboarding): empty form. */
  private populate(details: BillingDetails | null): void {
    if (!details) {
      this.form.reset();
      return;
    }

    this.form.reset({
      legalName: details.legalName,
      cnpj: details.cnpj,
      stateRegistration: details.stateRegistration,
      financeEmail: details.financeEmail,
      ...details.address,
    });
  }
}
