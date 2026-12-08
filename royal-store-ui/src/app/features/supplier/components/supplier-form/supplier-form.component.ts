import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { AsyncPipe } from '@angular/common';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { tap } from 'rxjs';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { SupplierFacade } from '../../facade/supplier.facade';
import { Supplier, SupplierFormControls } from '../../interfaces/supplier.interface';
import { SupplierRequest } from '../../interfaces/supplier-request.interface';
import { InputFieldComponent } from '@app/shared/components/form-fields/input-field/input-field.component';
import { PhoneInputFieldComponent } from '@app/shared/components/form-fields/phone-input-field/phone-input-field.component';
import { phoneValidator } from '@app/shared/validators/phone.validator';
import { DocumentInputFieldComponent } from '@app/shared/components/form-fields/document-input-field/document-input-field.component';
import { documentValidator } from '@app/shared/validators/document.validator';
import { FormLayoutComponent } from '@app/shared/components/layouts/form-layout/form-layout.component';
import { ButtonComponent } from '@app/shared/components/button/button.component';
import { SwitchComponent } from '@app/shared/components/switch/switch.component';
import { DetailsSidebarService } from '@app/shared/services/details-sidebar.service';
import { NotificationService } from '@app/shared/services/notification.service';
import { SelectFieldComponent } from '@app/shared/components/form-fields/select-field/select-field.component';
import { ZipcodeInputFieldComponent } from '@app/shared/components/form-fields/zipcode-input-field/zipcode-input-field.component';
import { ZipCodeAddress } from '@app/shared/interfaces/zip-code-address.interface';
import { onlyDigits } from '@app/shared/utils/mask.util';
import {
  applyZipCodeLookup,
  clearZipCodeLookupFields,
  lockZipCodeLookupFields,
  openZipCodeLookupFields,
  STATE_OPTIONS,
  ZIP_CODE_PATTERN,
} from '@app/shared/utils/postal-address-form.util';

@Component({
  selector: 'app-supplier-form',
  imports: [
    AsyncPipe,
    ReactiveFormsModule,
    TranslatePipe,
    InputFieldComponent,
    PhoneInputFieldComponent,
    DocumentInputFieldComponent,
    SelectFieldComponent,
    ZipcodeInputFieldComponent,
    FormLayoutComponent,
    ButtonComponent,
    SwitchComponent,
  ],
  templateUrl: './supplier-form.component.html',
  styleUrl: './supplier-form.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SupplierFormComponent {
  private readonly supplierFacade = inject(SupplierFacade);
  private readonly detailsSidebarService = inject(DetailsSidebarService);
  private readonly notificationService = inject(NotificationService);
  private readonly translateService = inject(TranslateService);

  protected readonly stateOptions = STATE_OPTIONS;

  protected readonly formGroup = this.buildFormGroup();

  /**
   * The supplier being edited; null while creating (the list clears it before opening the drawer).
   * The form is filled when a supplier arrives — once per supplier, so toggling its status (which
   * updates the same supplier in the store) never wipes what was typed.
   */
  protected readonly selectedSupplier$ = this.supplierFacade.selectedSupplier$.pipe(
    tap(supplier => {
      if (supplier && supplier.id !== this.formGroup.controls.id.value) {
        this.populateForm(supplier);
      }
    }),
  );

  /** Also true while an edited supplier is still loading, so its form can't be sent half-filled. */
  protected readonly isLoading$ = this.supplierFacade.isLoading$;

  constructor() {
    // Closed only once the API accepted the change; on failure the drawer stays open with the input.
    this.supplierFacade.saved$.pipe(takeUntilDestroyed()).subscribe(() => this.onClose());
  }

  protected onClose(): void {
    this.supplierFacade.clearSelectedSupplier();
    this.detailsSidebarService.closeDrawer();
  }

  // Active is toggled immediately through its own endpoint, never part of the submit.
  protected onActiveChange(supplier: Supplier, active: boolean): void {
    if (active === supplier.isActive) {
      return;
    }

    if (active) {
      this.supplierFacade.activate(supplier.id);
    } else {
      this.supplierFacade.deactivate(supplier.id);
    }
  }

  protected onAddressFound(address: ZipCodeAddress): void {
    applyZipCodeLookup(this.formGroup.controls, address);
  }

  protected onZipCodeNotFound(): void {
    openZipCodeLookupFields(this.formGroup.controls);
    this.notificationService.warn({
      detail: this.translateService.instant('supplier.form.zipCodeNotFound'),
    });
  }

  protected onInvalidZipCode(): void {
    clearZipCodeLookupFields(this.formGroup.controls);
  }

  protected onSubmit(): void {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      return;
    }

    // Raw value: the address fields filled by the zip code lookup are disabled.
    const value = this.formGroup.getRawValue();
    const request: SupplierRequest = {
      name: (value.name ?? '').trim(),
      cnpj: this.normalize(value.cnpj),
      phone: this.normalize(value.phone),
      zipCode: onlyDigits(value.zipCode) || null,
      street: this.normalize(value.street),
      number: this.normalize(value.number),
      neighborhood: this.normalize(value.neighborhood),
      city: this.normalize(value.city),
      state: this.normalize(value.state),
      complement: this.normalize(value.complement),
    };

    if (value.id) {
      this.supplierFacade.updateSupplier(value.id, request);
    } else {
      this.supplierFacade.createSupplier(request);
    }
  }

  private normalize(value: string | null | undefined): string | null {
    const trimmed = value?.trim();
    return trimmed ? trimmed : null;
  }

  private populateForm(supplier: Supplier): void {
    this.formGroup.reset({
      id: supplier.id,
      name: supplier.name,
      cnpj: supplier.cnpj,
      phone: supplier.phone,
      zipCode: supplier.zipCode,
      street: supplier.street,
      number: supplier.number,
      neighborhood: supplier.neighborhood,
      city: supplier.city,
      state: supplier.state,
      complement: supplier.complement,
    });
    // `reset` keeps each control's enabled state; a supplier picked after a
    // failed lookup on another one must start locked again.
    lockZipCodeLookupFields(this.formGroup.controls);
  }

  /** Every address field is optional; the limits mirror `PostalAddress` on the API. */
  private buildFormGroup(): FormGroup<SupplierFormControls> {
    const group = new FormGroup<SupplierFormControls>({
      id: new FormControl(null),
      name: new FormControl(null, [Validators.required, Validators.maxLength(150)]),
      cnpj: new FormControl(null, [documentValidator]),
      phone: new FormControl(null, [phoneValidator]),
      zipCode: new FormControl(null, [Validators.pattern(ZIP_CODE_PATTERN)]),
      street: new FormControl(null, [Validators.maxLength(200)]),
      number: new FormControl(null, [Validators.maxLength(20)]),
      neighborhood: new FormControl(null, [Validators.maxLength(100)]),
      city: new FormControl(null, [Validators.maxLength(100)]),
      state: new FormControl(null),
      complement: new FormControl(null, [Validators.maxLength(100)]),
    });
    lockZipCodeLookupFields(group.controls);
    return group;
  }
}
