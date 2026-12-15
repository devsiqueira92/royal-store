import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  LOCALE_ID,
  OnInit,
  untracked,
} from '@angular/core';
import { CurrencyPipe, formatDate } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { SkeletonModule } from 'primeng/skeleton';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { InputFieldComponent } from '@app/shared/components/form-fields/input-field/input-field.component';
import { SelectFieldComponent } from '@app/shared/components/form-fields/select-field/select-field.component';
import { CnpjInputFieldComponent } from '@app/shared/components/form-fields/cnpj-input-field/cnpj-input-field.component';
import { cnpjValidator } from '@app/shared/validators/cnpj.validator';
import { FEATURE_FLAGS } from '@app/core/feature-flags/feature-flags';
import { ZipcodeInputFieldComponent } from '@app/shared/components/form-fields/zipcode-input-field/zipcode-input-field.component';
import { ZipCodeAddress } from '@app/shared/interfaces/zip-code-address.interface';
import { NotificationService } from '@app/shared/services/notification.service';
import { BillingAccessService } from '@app/core/billing-access/billing-access.service';
import { onlyDigits } from '@app/shared/utils/mask.util';
import {
  applyZipCodeLookup,
  clearZipCodeLookupFields,
  lockZipCodeLookupFields,
  openZipCodeLookupFields,
  STATE_OPTIONS,
  ZipCodeLookupControls,
} from '@app/shared/utils/postal-address-form.util';
import { PlainDatePipe } from '@app/shared/pipes/plain-date.pipe';
import {
  BillingDetails,
  BillingDetailsFormControls,
  Invoice,
  InvoiceDocument,
  InvoiceStatus,
} from '../../interfaces/user-account.interface';
import { AddonView, isChangeable } from '../../interfaces/subscription.interface';
import { AccountFacade } from '../../facade/account.facade';
import { SubscriptionFacade } from '../../facade/subscription.facade';
import { AccountActionService } from '../../services/account-action.service';
import { SubscriptionPlanComponent } from '../subscription-plan/subscription-plan.component';
import { SubscriptionAddonsComponent } from '../subscription-addons/subscription-addons.component';
import { SubscriptionCouponComponent } from '../subscription-coupon/subscription-coupon.component';
import { PaymentMethodDialogComponent } from '../payment-method-dialog/payment-method-dialog.component';
import { InvoicePaymentDialogComponent } from '../invoice-payment-dialog/invoice-payment-dialog.component';
import {
  focusFirstInvalid,
  stateRegistrationValidator,
  zipCodeValidator,
} from '../../utils/account-validators';

export interface InvoiceDownload {
  invoice: Invoice;
  document: InvoiceDocument;
}

type TagSeverity = 'success' | 'warn' | 'danger' | 'secondary' | 'info';

/** The state registration of a store with none — what the API and the fiscal documents expect. */
const STATE_REGISTRATION_EXEMPT = 'ISENTO';

const INVOICE_SEVERITY: Record<InvoiceStatus, TagSeverity> = {
  paid: 'success',
  pending: 'warn',
  cancelled: 'secondary',
};

/**
 * Tab `billing` — subscription (plan, integrations, coupons, Customer Portal) from `api/billing/*`;
 * fiscal data, invoice address and invoices from `api/account/*`. Both through NgRx.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-account-billing-tab',
  imports: [
    CheckboxModule,
    CurrencyPipe,
    ReactiveFormsModule,
    TranslatePipe,
    ButtonModule,
    SkeletonModule,
    TableModule,
    TagModule,
    TooltipModule,
    InputFieldComponent,
    SelectFieldComponent,
    ZipcodeInputFieldComponent,
    CnpjInputFieldComponent,
    PlainDatePipe,
    SubscriptionPlanComponent,
    SubscriptionAddonsComponent,
    SubscriptionCouponComponent,
    PaymentMethodDialogComponent,
    InvoicePaymentDialogComponent,
  ],
  providers: [AccountActionService],
  templateUrl: './account-billing-tab.component.html',
  styleUrl: './account-billing-tab.component.scss',
})
export class AccountBillingTabComponent implements OnInit {
  private readonly facade = inject(AccountFacade);
  private readonly subscriptionFacade = inject(SubscriptionFacade);
  private readonly actions = inject(AccountActionService);
  private readonly translate = inject(TranslateService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly notificationService = inject(NotificationService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly locale = inject(LOCALE_ID);
  private readonly billingAccess = inject(BillingAccessService);

  /** Fiscal data (billing details) only while NFC-e issuing is released. */
  protected readonly fiscalEnabled = inject(FEATURE_FLAGS).fiscal;

  private readonly detailsSettled = this.facade.settled('billingDetails');
  private readonly invoicesSettled = this.facade.settled('invoices');

  protected readonly billingSettled = computed(() => this.detailsSettled() && this.invoicesSettled());
  protected readonly invoices = this.facade.invoices;
  protected readonly saving = this.facade.pending('saveBilling');

  protected readonly subscription = this.subscriptionFacade.subscription;
  protected readonly subscriptionSettled = this.subscriptionFacade.settled;
  protected readonly subscriptionFailed = computed(() => this.subscriptionFacade.subscriptionStatus() === 'error');
  protected readonly addons = this.subscriptionFacade.addons;
  protected readonly pendingAddonCodes = this.subscriptionFacade.pendingAddonCodes;
  protected readonly redeeming = this.subscriptionFacade.pending('redeemCoupon');
  protected readonly openingPortal = this.subscriptionFacade.pending('openPortal');
  protected readonly openingPaymentMethod = this.subscriptionFacade.pending('openPaymentMethod');
  protected readonly paymentSession = this.subscriptionFacade.paymentSession;
  protected readonly invoicePayment = this.subscriptionFacade.invoicePayment;
  protected readonly canceling = this.subscriptionFacade.pending('cancelSubscription');
  protected readonly resuming = this.subscriptionFacade.pending('resumeSubscription');
  private readonly pendingRequests = this.subscriptionFacade.pendingRequests;
  protected readonly changeable = computed(() => {
    const subscription = this.subscription();
    return subscription !== null && isChangeable(subscription.status);
  });
  protected readonly stateOptions = STATE_OPTIONS;

  protected readonly form = new FormGroup<BillingDetailsFormControls>({
    legalName: new FormControl(null, [Validators.required, Validators.maxLength(150)]),
    cnpj: new FormControl(null, [Validators.required, cnpjValidator]),
    stateRegistration: new FormControl(null, [Validators.required, stateRegistrationValidator]),
    stateRegistrationExempt: new FormControl(false, { nonNullable: true }),
    financeEmail: new FormControl(null, [Validators.required, Validators.email]),
    zipCode: new FormControl(null, [Validators.required, zipCodeValidator]),
    street: new FormControl(null, [Validators.required, Validators.maxLength(150)]),
    number: new FormControl(null, [Validators.required, Validators.maxLength(10)]),
    complement: new FormControl(null, [Validators.maxLength(60)]),
    district: new FormControl(null, [Validators.required, Validators.maxLength(80)]),
    city: new FormControl(null, [Validators.required, Validators.maxLength(80)]),
    state: new FormControl(null, [Validators.required]),
  });

  /** Filled from the zip code (ViaCEP); this form calls the neighborhood `district`. */
  private readonly lookupControls: ZipCodeLookupControls = {
    street: this.form.controls.street,
    neighborhood: this.form.controls.district,
    city: this.form.controls.city,
    state: this.form.controls.state,
  };

  constructor() {
    // "Isento": the registration is the literal ISENTO, locked; unchecking clears it for a number.
    this.form.controls.stateRegistrationExempt.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(exempt => {
        const registration = this.form.controls.stateRegistration;
        registration.setValue(exempt ? STATE_REGISTRATION_EXEMPT : null);
        this.applyStateRegistrationLock(exempt);
        if (!exempt) {
          registration.markAsUntouched();
        }
      });

    // Every subscription refresh (a paid invoice, a resumed plan) may lift the read-only lock: read it again.
    effect(() => {
      if (this.subscription()) {
        untracked(() => this.billingAccess.load());
      }
    });

    // Only the details feed the form: a plan or invoice refresh must not wipe unsaved edits.
    effect(() => {
      if (this.detailsSettled()) {
        this.populate(this.facade.billingDetails());
      }
    });
  }

  ngOnInit(): void {
    this.facade.loadBilling();
    this.subscriptionFacade.load();
    this.handleCheckoutReturn();
  }

  protected onReloadSubscription(): void {
    this.subscriptionFacade.load();
  }

  protected onManagePortal(): void {
    this.subscriptionFacade.openPortal();
  }

  protected onAddPaymentMethod(): void {
    this.subscriptionFacade.openPaymentMethod();
  }

  protected onPaymentMethodCompleted(): void {
    this.subscriptionFacade.paymentMethodCompleted();
  }

  protected onPaymentMethodClosed(): void {
    this.subscriptionFacade.closePaymentMethod();
  }

  /** Stops billing at the end of the paid period: confirm first. */
  protected onCancelSubscription(): void {
    const endsAt = this.subscription()?.currentPeriodEndsAt;
    this.actions.confirm('cancelSubscription', () => this.subscriptionFacade.cancelSubscription(), {
      date: endsAt ? formatDate(endsAt, 'dd/MM/yyyy', this.locale) : '—',
    });
  }

  protected onResumeSubscription(): void {
    this.subscriptionFacade.resumeSubscription();
  }

  protected onPayInvoice(invoice: Invoice): void {
    this.subscriptionFacade.openInvoicePayment(invoice.id, invoice.number);
  }

  protected isPayingInvoice(invoice: Invoice): boolean {
    return this.pendingRequests().includes(`invoice:${invoice.id}`);
  }

  protected onInvoicePaymentCompleted(): void {
    this.subscriptionFacade.invoicePaymentCompleted();
  }

  protected onInvoicePaymentClosed(): void {
    this.subscriptionFacade.closeInvoicePayment();
  }

  /**
   * Back from a payment method that had to leave the page (bank redirect), `?paymentMethod=saved`. Cards finish
   * inside the dialog instead. "Saved" only means the form was completed: the card becomes the default when the
   * webhook arrives. The query is then dropped, so a reload does not repeat the toast.
   */
  private handleCheckoutReturn(): void {
    if (this.route.snapshot.queryParamMap.get('invoicePayment') === 'done') {
      this.subscriptionFacade.invoicePaymentCompleted();
      void this.router.navigate([], {
        relativeTo: this.route,
        queryParams: { invoicePayment: null },
        queryParamsHandling: 'merge',
        replaceUrl: true,
      });
    }

    const result = this.route.snapshot.queryParamMap.get('paymentMethod');
    if (result !== 'saved' && result !== 'canceled') {
      return;
    }

    if (result === 'saved') {
      this.actions.toast('paymentMethodSaved');
    }
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { paymentMethod: null },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }

  protected onAddAddon(addonCode: string): void {
    this.subscriptionFacade.addAddon(addonCode);
  }

  /** Removal stops the integration at the provider: confirm first. */
  protected onRemoveAddon({ item }: AddonView): void {
    this.actions.confirm('removeAddon', () => this.subscriptionFacade.removeAddon(item.code), {
      name: item.name,
    });
  }

  protected onRedeemCoupon(code: string): void {
    this.subscriptionFacade.redeemCoupon(code);
  }

  protected invoiceSeverityOf(invoice: Invoice): TagSeverity {
    return INVOICE_SEVERITY[invoice.status];
  }

  protected onAddressFound(address: ZipCodeAddress): void {
    applyZipCodeLookup(this.lookupControls, address);
  }

  protected onZipCodeNotFound(): void {
    openZipCodeLookupFields(this.lookupControls);
    this.notificationService.warn({
      detail: this.translate.instant('account.billing.details.zipCodeNotFound'),
    });
  }

  protected onInvalidZipCode(): void {
    clearZipCodeLookupFields(this.lookupControls);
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
        zipCode: onlyDigits(value.zipCode),
        // Locked lookup fields skip `required` (disabled): a blank one is left for the API to reject.
        street: (value.street ?? '').trim(),
        number: value.number!.trim(),
        complement: value.complement?.trim() || null,
        district: (value.district ?? '').trim(),
        city: (value.city ?? '').trim(),
        state: value.state ?? '',
      },
    };

    this.facade.saveBillingDetails(details);
  }

  protected onDownload({ invoice, document }: InvoiceDownload): void {
    // Stripe's own PDF; the NF-e XML comes with the fiscal integration.
    if (document === 'pdf' && invoice.pdfUrl) {
      window.open(invoice.pdfUrl, '_blank', 'noopener');
      return;
    }
    this.actions.toast('download', 'success', {
      document: this.translate.instant(`account.billing.invoices.download.${document}`),
      number: invoice.number,
    });
  }

  /** Null = the store never filled its fiscal data in (optional at onboarding): empty form. */
  private populate(details: BillingDetails | null): void {
    if (details) {
      this.form.reset({
        legalName: details.legalName,
        cnpj: details.cnpj,
        stateRegistration: details.stateRegistration,
        stateRegistrationExempt: details.stateRegistration.toUpperCase() === STATE_REGISTRATION_EXEMPT,
        financeEmail: details.financeEmail,
        ...details.address,
      });
    } else {
      this.form.reset();
    }

    // `reset` keeps each control's enabled state: discarding after a failed
    // lookup must lock the address fields again.
    lockZipCodeLookupFields(this.lookupControls);
    this.applyStateRegistrationLock(this.form.controls.stateRegistrationExempt.value);
  }

  /** Disabled controls still go out in `getRawValue()`, so ISENTO reaches the API. */
  private applyStateRegistrationLock(exempt: boolean): void {
    const registration = this.form.controls.stateRegistration;
    if (exempt) {
      registration.disable({ emitEvent: false });
    } else {
      registration.enable({ emitEvent: false });
    }
  }
}
