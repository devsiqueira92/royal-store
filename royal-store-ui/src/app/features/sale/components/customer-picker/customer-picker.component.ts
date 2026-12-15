import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  input,
  output,
  signal,
} from '@angular/core';
import { CurrencyPipe, PercentPipe } from '@angular/common';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { SwitchComponent } from '@app/shared/components/switch/switch.component';
import { InputFieldComponent } from '@app/shared/components/form-fields/input-field/input-field.component';
import { DatepickerFieldComponent } from '@app/shared/components/form-fields/datepicker-field/datepicker-field.component';
import { formatDateOnly } from '@app/shared/utils/date-only.util';
import { ContactConsentFieldComponent } from '@app/features/customer/components/contact-consent-field/contact-consent-field.component';
import { ContactConsentRequest } from '@app/features/customer/interfaces/contact-consent.interface';
import { CreateCustomerRequest } from '@app/features/customer/interfaces/create-customer-request.interface';
import { RfmSegment } from '@app/features/customer/interfaces/customer-purchase.interface';
import { RFM_SEGMENT_ICONS } from '@app/features/customer/utils/rfm-segment.util';
import { Customer } from '../../interfaces/customer.interface';

/** Page size of the customer search API: a full page means there may be more matches. */
const SEARCH_PAGE_SIZE = 5;
/** Same limit as the full customer form / API. */
const NAME_MAX_LENGTH = 150;

interface QuickCustomerFormControls {
  name: FormControl<string>;
  /** Datepicker binds `Date`; sent as `yyyy-MM-dd`. */
  birthDate: FormControl<Date | null>;
}

/**
 * Picks who the sale is for — no customer is a valid counter sale. Once one is picked, it shows the
 * cashback this purchase earns them (informational only) and lets the cashier redeem their balance.
 */
@Component({
  selector: 'app-customer-picker',
  imports: [
    CurrencyPipe,
    PercentPipe,
    ReactiveFormsModule,
    TranslatePipe,
    ButtonModule,
    IconFieldModule,
    InputIconModule,
    InputTextModule,
    SwitchComponent,
    InputFieldComponent,
    DatepickerFieldComponent,
    ContactConsentFieldComponent,
  ],
  templateUrl: './customer-picker.component.html',
  styleUrl: './customer-picker.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CustomerPickerComponent {
  /** Search results, at most one page of the API. */
  customers = input.required<Customer[]>();
  /** A search request is in flight. */
  loading = input<boolean>(false);
  search = input.required<FormControl<string>>();
  selected = input<Customer | null>(null);
  /** RFM segment of the selected customer; null while loading. */
  segment = input<RfmSegment | null>(null);
  /** Loyalty module on: off hides tier, cashback rate, earnings and balance. */
  loyaltyEnabled = input<boolean>(true);
  /** Tier cashback as a 0..1 rate. */
  cashbackRate = input<number>(0);
  /** Cashback this sale will credit to the selected customer. */
  cashbackEarned = input<number>(0);
  /** Usable balance of the selected customer; null while loading or when there is none. */
  cashbackBalance = input<number | null>(null);
  useCashback = input<boolean>(false);
  /** A quick-add request is in flight. */
  creating = input<boolean>(false);

  customerSelected = output<string | null>();
  cashbackToggled = output<boolean>();
  /** Quick add: name, optional birth date and whether they accept to be phoned. The parent creates it
   * and selects the result. */
  customerCreated = output<CreateCustomerRequest>();

  protected readonly segmentIcon = computed(() => {
    const segment = this.segment();
    return segment ? RFM_SEGMENT_ICONS[segment] : null;
  });

  protected readonly mayHaveMore = computed(
    () => this.customers().length >= SEARCH_PAGE_SIZE,
  );

  protected readonly createOpen = signal(false);
  protected readonly today = new Date();
  protected readonly createForm = new FormGroup<QuickCustomerFormControls>({
    name: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(NAME_MAX_LENGTH)],
    }),
    birthDate: new FormControl<Date | null>(null),
  });
  protected readonly contactConsentRequest = signal<ContactConsentRequest | null>(null);

  constructor() {
    // The created customer comes back selected: the quick form is done.
    effect(() => {
      if (this.selected()) {
        this.createOpen.set(false);
      }
    });
  }

  /** Starts from the search term, which is usually the name the cashier just typed. */
  protected openCreate(): void {
    const term = this.search().value.trim();
    this.createForm.reset({ name: /\d/.test(term) ? '' : term, birthDate: null });
    this.contactConsentRequest.set(null);
    this.createOpen.set(true);
  }

  protected cancelCreate(event?: Event): void {
    // Escape here closes the form, not the checkout page (document-level shortcut).
    event?.stopPropagation();
    if (!this.creating()) {
      this.createOpen.set(false);
    }
  }

  protected submitCreate(event?: Event): void {
    event?.preventDefault();
    if (this.creating()) {
      return;
    }
    if (this.createForm.invalid) {
      this.createForm.markAllAsTouched();
      return;
    }

    const { name, birthDate } = this.createForm.getRawValue();
    this.customerCreated.emit({
      name: name.trim(),
      birthDate: formatDateOnly(birthDate),
      contactConsent: this.contactConsentRequest() ?? undefined,
    });
  }

  protected initial(name: string): string {
    return name.trim().charAt(0).toUpperCase();
  }
}
