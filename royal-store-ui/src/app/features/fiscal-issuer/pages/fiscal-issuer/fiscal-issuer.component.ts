import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  OnInit,
  Signal,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { MessageModule } from 'primeng/message';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { map, startWith } from 'rxjs';
import { Options } from '@app/shared/interceptors/options.interface';
import { CnpjInputFieldComponent } from '@app/shared/components/form-fields/cnpj-input-field/cnpj-input-field.component';
import { InputFieldComponent } from '@app/shared/components/form-fields/input-field/input-field.component';
import { PasswordFieldComponent } from '@app/shared/components/form-fields/password-field/password-field.component';
import { SelectFieldComponent } from '@app/shared/components/form-fields/select-field/select-field.component';
import { ZipcodeInputFieldComponent } from '@app/shared/components/form-fields/zipcode-input-field/zipcode-input-field.component';
import { ZipCodeAddress } from '@app/shared/interfaces/zip-code-address.interface';
import { PlainDatePipe } from '@app/shared/pipes/plain-date.pipe';
import { NotificationService } from '@app/shared/services/notification.service';
import { onlyDigits } from '@app/shared/utils/mask.util';
import {
  applyZipCodeLookup,
  clearZipCodeLookupFields,
  lockZipCodeLookupFields,
  openZipCodeLookupFields,
  STATE_OPTIONS,
  ZipCodeLookupControls,
} from '@app/shared/utils/postal-address-form.util';
import { cnpjValidator } from '@app/shared/validators/cnpj.validator';
import { AccountFacade } from '@app/features/profile/facade/account.facade';
import { CertificateUploadComponent } from '../../components/certificate-upload/certificate-upload.component';
import { FiscalIssuerFacade } from '../../facade/fiscal-issuer.facade';
import {
  CertificateFile,
  FiscalEnvironment,
  FiscalIssuer,
  TaxRegime,
} from '../../interfaces/fiscal-issuer.interface';
import {
  certificateStatusOf,
  ENVIRONMENT_VALUES,
  enumOptions,
  issuerStateRegistrationValidator,
  issuerZipCodeValidator,
  TAX_REGIME_VALUES,
} from '../../utils/fiscal-issuer.util';

type TagSeverity = 'success' | 'warn' | 'danger' | 'secondary' | 'info';

const CERTIFICATE_SEVERITY: Record<ReturnType<typeof certificateStatusOf>, TagSeverity> = {
  missing: 'secondary',
  valid: 'success',
  expiring: 'warn',
  expired: 'danger',
};

/**
 * The store as NFC-e issuer: company data, CRT, environment and its registration at the fiscal provider
 * (A1 certificate and CSC). The certificate only travels in the save request: the API forwards it and never keeps it.
 */
@Component({
  imports: [
    ReactiveFormsModule,
    TranslatePipe,
    ButtonModule,
    MessageModule,
    SkeletonModule,
    TagModule,
    TooltipModule,
    PlainDatePipe,
    InputFieldComponent,
    SelectFieldComponent,
    PasswordFieldComponent,
    CnpjInputFieldComponent,
    ZipcodeInputFieldComponent,
    CertificateUploadComponent,
  ],
  templateUrl: './fiscal-issuer.component.html',
  styleUrl: './fiscal-issuer.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FiscalIssuerComponent implements OnInit {
  private readonly facade = inject(FiscalIssuerFacade);
  private readonly translate = inject(TranslateService);
  private readonly notificationService = inject(NotificationService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly destroyRef = inject(DestroyRef);
  private readonly accountFacade = inject(AccountFacade);

  protected readonly issuer = this.facade.issuer;
  protected readonly isLoaded = this.facade.isLoaded;
  protected readonly isSaving = this.facade.isSaving;
  /** First setup: certificate and CSC are required, there is nothing at the provider yet. */
  protected readonly isFirstSetup = computed(() => this.isLoaded() && !this.issuer()?.registeredAtProvider);

  /** The store's billing details (Perfil › Dados de cobrança): null when absent or not an admin. */
  protected readonly billingDetails = this.accountFacade.billingDetails;

  protected readonly certificate = signal<CertificateFile | null>(null);
  protected readonly certificateMissing = signal(false);

  protected readonly stateOptions = STATE_OPTIONS;
  // `select-field` shows `description` as is: translated here, again on every language change.
  protected readonly taxRegimeOptions = this.translated(enumOptions(TAX_REGIME_VALUES, 'fiscalIssuer.taxRegime'));
  protected readonly environmentOptions = this.translated(enumOptions(ENVIRONMENT_VALUES, 'fiscalIssuer.environment'));

  protected readonly form = new FormGroup({
    legalName: new FormControl<string | null>(null, [Validators.required, Validators.maxLength(150)]),
    tradeName: new FormControl<string | null>(null, [Validators.maxLength(150)]),
    cnpj: new FormControl<string | null>(null, [Validators.required, cnpjValidator]),
    stateRegistration: new FormControl<string | null>(null, [Validators.required, issuerStateRegistrationValidator]),
    zipCode: new FormControl<string | null>(null, [Validators.required, issuerZipCodeValidator]),
    street: new FormControl<string | null>(null, [Validators.required, Validators.maxLength(150)]),
    number: new FormControl<string | null>(null, [Validators.required, Validators.maxLength(10)]),
    complement: new FormControl<string | null>(null, [Validators.maxLength(60)]),
    district: new FormControl<string | null>(null, [Validators.required, Validators.maxLength(80)]),
    city: new FormControl<string | null>(null, [Validators.required, Validators.maxLength(80)]),
    state: new FormControl<string | null>(null, [Validators.required]),
    taxRegime: new FormControl<string | null>(String(TaxRegime.Mei), [Validators.required]),
    environment: new FormControl<string | null>(String(FiscalEnvironment.Homologation), [Validators.required]),
    nfceSeries: new FormControl<string | null>('1', [Validators.required, Validators.pattern(/^\d{1,3}$/), Validators.min(1), Validators.max(889)]),
    certificatePassword: new FormControl<string | null>(null),
    csc: new FormControl<string | null>(null, [Validators.maxLength(36)]),
    cscId: new FormControl<string | null>(null, [Validators.pattern(/^\d{1,6}$/)]),
  });

  private readonly lookupControls: ZipCodeLookupControls = {
    street: this.form.controls.street,
    neighborhood: this.form.controls.district,
    city: this.form.controls.city,
    state: this.form.controls.state,
  };

  private readonly environmentValue = toSignal(
    this.form.controls.environment.valueChanges.pipe(startWith(this.form.controls.environment.value)),
  );
  protected readonly isProduction = computed(() => this.environmentValue() === String(FiscalEnvironment.Production));

  private readonly taxRegimeValue = toSignal(
    this.form.controls.taxRegime.valueChanges.pipe(startWith(this.form.controls.taxRegime.value)),
  );
  /** Which ICMS table the store's tax profiles must use. */
  protected readonly icmsTable = computed(() => (this.taxRegimeValue() === String(TaxRegime.Normal) ? 'cst' : 'csosn'));

  protected readonly certificateStatus = computed(() => {
    const issuer = this.issuer();
    return certificateStatusOf(issuer?.registeredAtProvider ?? false, issuer?.certificateExpiresOn ?? null);
  });
  protected readonly certificateSeverity = computed(() => CERTIFICATE_SEVERITY[this.certificateStatus()]);

  constructor() {
    effect(() => {
      if (this.isLoaded()) {
        this.populate(this.issuer());
      }
    });

    // Password with the certificate; CSC and its id together, and both on the first setup.
    effect(() => {
      this.setRequired(this.form.controls.certificatePassword, this.certificate() !== null);
      this.syncCscValidators();
    });
    this.form.controls.csc.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.syncCscValidators());
    this.form.controls.cscId.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.syncCscValidators());

    this.facade.saved$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.notificationService.success({ detail: this.translate.instant('fiscalIssuer.saved') });
    });
  }

  ngOnInit(): void {
    this.facade.load();
    this.accountFacade.loadBillingDetails();
  }

  /**
   * Copies company and address from the billing details: the usual case is the same CNPJ. Each stays its own record:
   * nothing changes until the issuer is saved, and "Descartar" brings back what was there.
   */
  protected useBillingDetails(): void {
    const details = this.billingDetails();
    if (!details) {
      return;
    }

    const { legalName, cnpj, stateRegistration, address } = details;
    // The NFC-e needs a numeric IE: an exempt billing profile ("ISENTO") leaves the field as it was.
    const numericIe = /^\d+$/.test(stateRegistration);
    this.form.patchValue({
      legalName,
      cnpj,
      ...(numericIe ? { stateRegistration } : {}),
      zipCode: address.zipCode,
      street: address.street,
      number: address.number,
      complement: address.complement,
      district: address.district,
      city: address.city,
      state: address.state,
    });
    this.form.markAsDirty();

    if (address.street && address.district && address.city && address.state) {
      lockZipCodeLookupFields(this.lookupControls);
    } else {
      openZipCodeLookupFields(this.lookupControls);
    }

    if (numericIe) {
      this.notificationService.success({ detail: this.translate.instant('fiscalIssuer.company.billingApplied') });
    } else {
      this.notificationService.warn({ detail: this.translate.instant('fiscalIssuer.company.billingAppliedNoIe') });
    }
  }

  protected onCertificateSelected(file: CertificateFile): void {
    this.certificate.set(file);
    this.certificateMissing.set(false);
  }

  protected onCertificateCleared(): void {
    this.certificate.set(null);
    this.form.controls.certificatePassword.reset();
  }

  protected onAddressFound(address: ZipCodeAddress): void {
    applyZipCodeLookup(this.lookupControls, address);
  }

  protected onZipCodeNotFound(): void {
    openZipCodeLookupFields(this.lookupControls);
    this.notificationService.warn({ detail: this.translate.instant('fiscalIssuer.address.zipCodeNotFound') });
  }

  protected onInvalidZipCode(): void {
    clearZipCodeLookupFields(this.lookupControls);
  }

  protected onReset(): void {
    this.populate(this.issuer());
  }

  protected onSubmit(): void {
    const certificate = this.certificate();
    this.certificateMissing.set(this.isFirstSetup() && !certificate);

    if (this.form.invalid || this.certificateMissing()) {
      this.form.markAllAsTouched();
      this.focusFirstInvalid();
      return;
    }

    const value = this.form.getRawValue();
    const csc = value.csc?.trim() || null;
    this.facade.save({
      legalName: value.legalName!.trim(),
      tradeName: value.tradeName?.trim() || null,
      cnpj: value.cnpj!,
      stateRegistration: onlyDigits(value.stateRegistration),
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
      taxRegime: Number(value.taxRegime) as TaxRegime,
      environment: Number(value.environment) as FiscalEnvironment,
      nfceSeries: Number(value.nfceSeries),
      certificateBase64: certificate?.base64 ?? null,
      certificatePassword: certificate ? value.certificatePassword : null,
      csc,
      cscId: csc ? Number(value.cscId) : null,
    });
  }

  /** Null = never set up: blank form with the usual MEI defaults. Secrets are always cleared. */
  private populate(issuer: FiscalIssuer | null): void {
    this.form.reset({
      legalName: issuer?.legalName ?? null,
      tradeName: issuer && issuer.tradeName !== issuer.legalName ? issuer.tradeName : null,
      cnpj: issuer?.cnpj ?? null,
      stateRegistration: issuer?.stateRegistration ?? null,
      ...(issuer?.address ?? {}),
      taxRegime: String(issuer?.taxRegime ?? TaxRegime.Mei),
      environment: String(issuer?.environment ?? FiscalEnvironment.Homologation),
      nfceSeries: String(issuer?.nfceSeries ?? 1),
      certificatePassword: null,
      csc: null,
      cscId: null,
    });
    this.certificate.set(null);
    this.certificateMissing.set(false);
    // `reset` keeps each control's enabled state: lock the looked-up fields again.
    if (issuer) {
      lockZipCodeLookupFields(this.lookupControls);
    }
  }

  private translated(options: Options[]): Signal<Options[]> {
    return toSignal(
      this.translate
        .stream(options.map(({ description }) => description))
        .pipe(map((texts: Record<string, string>) => options.map(o => ({ ...o, description: texts[o.description] })))),
      { initialValue: [] },
    );
  }

  private syncCscValidators(): void {
    const { csc, cscId } = this.form.controls;
    const required = this.isFirstSetup() || !!csc.value?.trim() || !!cscId.value?.trim();
    this.setRequired(csc, required);
    this.setRequired(cscId, required);
  }

  private setRequired(control: FormControl<string | null>, required: boolean): void {
    if (control.hasValidator(Validators.required) === required) {
      return;
    }
    if (required) {
      control.addValidators(Validators.required);
    } else {
      control.removeValidators(Validators.required);
    }
    control.updateValueAndValidity({ emitEvent: false });
  }

  private focusFirstInvalid(): void {
    queueMicrotask(() => {
      const control = this.host.nativeElement.querySelector<HTMLElement>('[formcontrolname].ng-invalid');
      const target = control?.matches('input, textarea')
        ? control
        : control?.querySelector<HTMLElement>('input, textarea, [role="combobox"], [tabindex="0"]');
      target?.focus();
    });
  }
}
