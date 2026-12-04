import { FormArray, FormControl, FormGroup } from '@angular/forms';
import { ContactConsent } from './contact-consent.interface';
import {
  CustomerAddress,
  CustomerAddressFormControls,
} from './customer-address.interface';

export interface Customer {
  id: string;
  name: string;
  document?: string | null;
  phone?: string | null;
  birthDate?: string | null;
  // Null while they do not accept to be phoned with offers and gifts.
  contactConsent: ContactConsent | null;
  loyaltyTierId: string;
  loyaltyTierName: string;
  loyaltyTierCashbackPercentage: number;
  isActive: boolean;
  // Null until the customer earns cashback for the first time.
  cashbackBalance: number | null;
  // Omitted from the list response.
  addresses?: CustomerAddress[];
}

export interface CustomerFormControls {
  id: FormControl<string | null>;
  name: FormControl<string | null>;
  document: FormControl<string | null>;
  phone: FormControl<string | null>;
  /** Datepicker binds `Date`; converted to `yyyy-MM-dd` on submit. */
  birthDate: FormControl<Date | null>;
  loyaltyTierId: FormControl<string | null>;
  addresses: FormArray<FormGroup<CustomerAddressFormControls>>;
}
