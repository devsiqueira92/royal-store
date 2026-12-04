import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  model,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { CheckboxModule } from 'primeng/checkbox';
import { uniqueId } from '@app/shared/utils/unique-id.util';
import { CustomerFacade } from '../../facade/customer.facade';
import {
  ContactConsent,
  ContactConsentRequest,
  ContactTerms,
} from '../../interfaces/contact-consent.interface';

type Status = 'ask' | 'willAccept' | 'accepted' | 'willWithdraw';

/**
 * Whether the customer accepts to be phoned with offers and gifts, with the text to read to them.
 *
 * Smart field: loads the texts by itself and hands the form what to send.
 */
@Component({
  selector: 'app-contact-consent-field',
  imports: [DatePipe, FormsModule, TranslatePipe, CheckboxModule],
  templateUrl: './contact-consent-field.component.html',
  styleUrl: './contact-consent-field.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ContactConsentFieldComponent {
  private readonly customerFacade = inject(CustomerFacade);

  /** The acceptance in force; null when there is none. */
  readonly consent = input<ContactConsent | null>(null);
  /** What to send when the form is saved; null while it is as it was. */
  readonly request = model<ContactConsentRequest | null>(null);

  private readonly published = toSignal(this.customerFacade.contactTerms$, {
    initialValue: [] as ContactTerms[],
  });

  /** What they accepted or, if they have not, what they would accept now. */
  protected readonly terms = computed(() => {
    const consent = this.consent();
    return consent
      ? this.published().find(({ version }) => version === consent.termsVersion)
      : this.published().at(-1);
  });

  protected readonly accepted = computed(() => this.request()?.accepted ?? !!this.consent());

  protected readonly status = computed((): Status => {
    if (this.accepted()) {
      return this.consent() ? 'accepted' : 'willAccept';
    }
    return this.consent() ? 'willWithdraw' : 'ask';
  });

  protected readonly inputId = uniqueId('contact-consent');
  protected readonly textId = `${this.inputId}-text`;
  protected readonly statusId = `${this.inputId}-status`;
  /** The box is announced with the text it accepts. */
  protected readonly describedBy = {
    input: { 'aria-describedby': `${this.textId} ${this.statusId}` },
  };

  constructor() {
    this.customerFacade.loadContactTerms();
  }

  protected toggle(accepted: boolean): void {
    const terms = this.terms();

    if (accepted === !!this.consent()) {
      this.request.set(null);
    } else if (!accepted) {
      this.request.set({ accepted });
    } else if (terms) {
      this.request.set({ accepted, termsVersion: terms.version });
    }
  }
}
