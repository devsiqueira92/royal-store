import {
  ChangeDetectionStrategy,
  Component,
  inject,
  input,
} from '@angular/core';
import { FormGroup } from '@angular/forms';
import {
  takeUntilDestroyed,
  toObservable,
  toSignal,
} from '@angular/core/rxjs-interop';
import {
  distinctUntilChanged,
  filter,
  map,
  merge,
  shareReplay,
  startWith,
  switchMap,
} from 'rxjs';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { CustomerAddressFormControls } from '../../interfaces/customer-address.interface';
import {
  buildCustomerAddressGroup,
  CustomerAddressFormArray,
  ZIP_CODE_LOOKUP_FIELDS,
  ZipCodeLookupField,
} from '../../utils/customer-address-form.util';
import { CustomerAddressFormComponent } from '../customer-address-form/customer-address-form.component';
import { NotificationService } from '@app/shared/services/notification.service';
import { ViaCepAddress } from '@app/shared/interfaces/via-cep.interface';

type AddressGroup = FormGroup<CustomerAddressFormControls>;

const sameGroups = (previous: AddressGroup[], current: AddressGroup[]) =>
  previous.length === current.length &&
  previous.every((group, index) => group === current[index]);

@Component({
  selector: 'app-customer-addresses',
  imports: [TranslatePipe, CustomerAddressFormComponent],
  templateUrl: './customer-addresses.component.html',
  styleUrl: './customer-addresses.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CustomerAddressesComponent {
  private readonly notificationService = inject(NotificationService);
  private readonly translateService = inject(TranslateService);

  addresses = input.required<CustomerAddressFormArray>();

  // Zoneless: push/removeAt/clear on a FormArray aren't signals. Every one of
  // them emits valueChanges, so the rows are read from there and only
  // re-emitted when the set of groups itself changes, not on each keystroke.
  private readonly groups$ = toObservable(this.addresses).pipe(
    switchMap(array =>
      array.valueChanges.pipe(
        startWith(null),
        map(() => [...array.controls]),
      ),
    ),
    distinctUntilChanged(sameGroups),
    shareReplay({ bufferSize: 1, refCount: true }),
  );

  protected readonly groups = toSignal(this.groups$, {
    initialValue: [] as AddressGroup[],
  });

  constructor() {
    // A customer has at most one default delivery address: checking one
    // unchecks the rest. The API enforces the same rule on save.
    this.groups$
      .pipe(
        switchMap(groups =>
          merge(
            ...groups.map(group =>
              group.controls.isDefaultDelivery.valueChanges.pipe(
                filter(Boolean),
                map(() => group),
              ),
            ),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe(selected => this.clearOtherDefaults(selected));
  }

  protected addAddress(): void {
    const array = this.addresses();
    // The API makes a customer's first address the default anyway.
    array.push(
      buildCustomerAddressGroup({ isDefaultDelivery: array.length === 0 }),
    );
  }

  protected removeAddress(index: number): void {
    this.addresses().removeAt(index);
  }

  /**
   * Clears what a previous zip code may have filled in, so an address from
   * another zip code isn't saved under this one, and opens the fields for the
   * user to type. Number, complement and notes are the user's own and stay.
   */
  protected handleZipCodeNotFound(group: AddressGroup): void {
    for (const field of ZIP_CODE_LOOKUP_FIELDS) {
      const control = group.controls[field];
      control.setValue(null);
      control.enable();
    }

    this.notificationService.warn({
      detail: this.translateService.instant('customer.address.zipCodeNotFound'),
    });
  }

  /**
   * The zip code was left empty or invalid: nothing backs the address fields
   * anymore, so they are cleared and locked until a lookup answers.
   */
  protected clearAddress(group: AddressGroup): void {
    for (const field of ZIP_CODE_LOOKUP_FIELDS) {
      const control = group.controls[field];
      control.setValue(null);
      control.disable();
    }
  }

  /**
   * Fills in what ViaCEP answered and locks the fields again, so they always
   * match the zip code. Blank answers (zip codes covering a whole town have no
   * street or neighborhood) clear the field instead of keeping a value from
   * another zip code. ViaCEP's `complemento` describes the zip code's range
   * ("lado ímpar"), not the customer's unit, so it is left alone.
   */
  protected applyAddress(group: AddressGroup, address: ViaCepAddress): void {
    const answers: Record<ZipCodeLookupField, string> = {
      street: address.logradouro,
      neighborhood: address.bairro,
      city: address.localidade,
      state: address.uf,
    };

    for (const field of ZIP_CODE_LOOKUP_FIELDS) {
      const control = group.controls[field];
      control.setValue(answers[field] || null);
      control.disable();
    }
  }

  private clearOtherDefaults(selected: AddressGroup): void {
    for (const group of this.addresses().controls) {
      const isDefault = group.controls.isDefaultDelivery;
      if (group !== selected && isDefault.value) {
        isDefault.setValue(false);
      }
    }
  }
}
