import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { rxResource, takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AsyncPipe } from '@angular/common';
import { CheckboxModule } from 'primeng/checkbox';
import { MessageModule } from 'primeng/message';
import { SelectButtonModule } from 'primeng/selectbutton';
import { TranslatePipe } from '@ngx-translate/core';
import { AuthFacade } from '@app-core/auth/facade/auth.facade';
import { AuthService } from '@app-core/auth/services/auth.service';
import { ButtonComponent } from '../../../../shared/components/button/button.component';
import { InputFieldComponent } from '../../../../shared/components/form-fields/input-field/input-field.component';
import { CnpjInputFieldComponent } from '@app/shared/components/form-fields/cnpj-input-field/cnpj-input-field.component';
import { cnpjValidator } from '@app/shared/validators/cnpj.validator';
import { PasswordFieldComponent } from '../../../../shared/components/form-fields/password-field/password-field.component';
import { LinkComponent } from '../../../../shared/components/form-fields/link/link.component';
import { RegisterRequest } from '@app/core/auth/interfaces/register-request.interface';
import { ContactConsentTerms } from '@app/core/auth/interfaces/contact-consent-terms.interface';
import { passwordsMatchValidator } from '@app/shared/validators/password-match.validator';
import { RegisterForm } from '../../models/register-form.interface';
import { DocumentType } from '@app/shared/interfaces/document-type.enum';
import { AuthShellComponent } from '../../components/auth-shell/auth-shell.component';

@Component({
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MessageModule,
    CheckboxModule,
    SelectButtonModule,
    ButtonComponent,
    AsyncPipe,
    InputFieldComponent,
    CnpjInputFieldComponent,
    PasswordFieldComponent,
    LinkComponent,
    TranslatePipe,
    AuthShellComponent,
  ],
  templateUrl: './register.component.html',
  styleUrl: './register.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RegisterComponent {
  private authFacade = inject(AuthFacade);
  private authService = inject(AuthService);

  protected readonly formGroup: FormGroup<RegisterForm> = this.buildForm();

  protected readonly documentTypeOptions = [
    { label: 'CNPJ', value: DocumentType.CNPJ },
    { label: 'CPF', value: DocumentType.CPF },
  ];

  protected readonly isLoading$ = this.authFacade.isLoading$;

  protected readonly registerError$ = this.authFacade.error$;

  /** The consent text shown beside the checkbox; its version is the proof of what was accepted. */
  protected readonly consentTerms = rxResource({ stream: () => this.authService.getConsentTerms() });
  /** Null while loading or after a failure: `value()` throws while the resource is in error. */
  protected readonly terms = computed<ContactConsentTerms | null>(() =>
    this.consentTerms.hasValue() ? this.consentTerms.value() : null,
  );

  private readonly documentType = toSignal(
    this.formGroup.controls.documentType.valueChanges,
    { initialValue: this.formGroup.controls.documentType.value },
  );

  /** CNPJ gets the masked field (alphanumeric format included); CPF a plain input. */
  protected readonly isCnpj = computed(() => this.documentType() === DocumentType.CNPJ);

  constructor() {
    this.applyDocumentRules(this.formGroup.controls.documentType.value);

    // A document typed for one type means nothing for the other: start over
    // with the new type's rules.
    this.formGroup.controls.documentType.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(type => {
        this.applyDocumentRules(type);
        this.formGroup.controls.document.reset();
      });
  }

  private applyDocumentRules(type: DocumentType | null): void {
    const document = this.formGroup.controls.document;
    document.setValidators(
      type === DocumentType.CNPJ
        ? [Validators.required, cnpjValidator]
        : [Validators.required],
    );
    document.updateValueAndValidity({ emitEvent: false });
  }

  private buildForm(): FormGroup<RegisterForm> {
    return new FormGroup<RegisterForm>(
      {
        email: new FormControl(null, [Validators.required, Validators.email]),
        document: new FormControl(null, [Validators.required]),
        documentType: new FormControl(DocumentType.CNPJ, [Validators.required]),
        storeName: new FormControl(null, [Validators.required]),
        password: new FormControl(null, [Validators.required, Validators.minLength(8)]),
        confirmPassword: new FormControl(null, [Validators.required]),
        consent: new FormControl(false, { nonNullable: true, validators: [Validators.requiredTrue] }),
      },
      { validators: passwordsMatchValidator() },
    );
  }

  protected onSubmit(): void {
    const terms = this.terms();
    if (this.formGroup.invalid || !terms) {
      this.formGroup.markAllAsTouched();
      return;
    }

    const { email, document, documentType, storeName, password } = this.formGroup.getRawValue();
    const request: RegisterRequest = {
      email: email!,
      document: document!,
      documentType: documentType!,
      storeName: storeName!,
      password: password!,
      contactConsentVersion: terms.version,
    };
    this.authFacade.register(request);
  }
}
