import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  ElementRef,
  input,
  output,
  viewChildren,
} from '@angular/core';
import { FormControl, FormGroup } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { TooltipModule } from 'primeng/tooltip';
import { InputNumberFieldComponent } from '@app/shared/components/form-fields/input-number-field/input-number-field.component';
import { uniqueId } from '@app/shared/utils/unique-id.util';
import { CardBrand } from '../../interfaces/payment-method.interface';
import { installmentCounts, parsePastedRates, RateGroup, RateGroupIssue } from '../../utils/card-rates.util';
import { MAX_INSTALLMENTS_LIMIT } from '../../utils/payment-method-form.util';
import { CardBrandIconComponent } from '../card-brand-icon/card-brand-icon.component';
import { FeeOption } from '../payment-fee-row/payment-fee-row.component';

/** A change of rates by installment count; null clears the count. */
export type RatesPatch = Record<number, number | null>;

/**
 * One table of acquirer rates and the brands that share it. Presentational: every change is emitted.
 * Made for typing a whole table: Enter goes to the next count, and a pasted table fills every row.
 */
@Component({
  selector: 'app-brand-rate-group',
  imports: [TranslatePipe, ButtonModule, CardBrandIconComponent, InputNumberFieldComponent, TooltipModule],
  templateUrl: './brand-rate-group.component.html',
  styleUrl: './brand-rate-group.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BrandRateGroupComponent {
  readonly group = input.required<RateGroup>();
  readonly issue = input<RateGroupIssue | null>(null);
  /** Its own brands and the ones no other group has. */
  readonly brandOptions = input.required<FeeOption<CardBrand>[]>();
  readonly maxInstallments = input.required<number>();
  /** A debit card's only row takes the "Débito" line of a pasted table. */
  readonly isDebit = input(false);
  /** The only group: without brands it stands for all of them, and it cannot be removed. */
  readonly single = input(false);

  readonly brandToggled = output<CardBrand>();
  readonly ratesChanged = output<RatesPatch>();
  readonly duplicated = output<void>();
  readonly removed = output<void>();

  protected readonly uid = uniqueId('rates');
  protected readonly counts = computed(() => installmentCounts(this.maxInstallments()));
  private readonly fields = viewChildren<InputNumberFieldComponent, ElementRef<HTMLElement>>(InputNumberFieldComponent, {
    read: ElementRef,
  });

  /** One control per possible count, by count; only the first `maxInstallments` are shown. */
  protected readonly form = new FormGroup<Record<string, FormControl<number | null>>>(
    Object.fromEntries(
      installmentCounts(MAX_INSTALLMENTS_LIMIT).map(count => [count, new FormControl<number | null>(null)]),
    ),
  );

  /** The brands' names, or null for the group that stands for the others. */
  protected readonly title = computed(() => {
    const { brands } = this.group();
    return brands.length
      ? this.brandOptions()
          .filter(({ value }) => brands.includes(value))
          .map(({ label }) => label)
          .join(', ')
      : null;
  });

  /** In the order of the chips; the generic card for the group that stands for the others. */
  protected readonly logos = computed<(CardBrand | null)[]>(() => {
    const { brands } = this.group();
    return brands.length
      ? this.brandOptions()
          .map(({ value }) => value)
          .filter(value => brands.includes(value))
      : [null];
  });

  constructor() {
    // The group is the source: rates loaded, pasted or duplicated are written into the fields.
    effect(() => {
      const { rates } = this.group();
      for (const [count, control] of Object.entries(this.form.controls)) {
        const rate = rates[Number(count)] ?? null;
        if (control.value !== rate) {
          control.setValue(rate);
        }
      }
    });
  }

  /** On leaving the field. */
  protected commit(count: number): void {
    const rate = this.form.controls[count].value;
    if (rate !== (this.group().rates[count] ?? null)) {
      this.ratesChanged.emit({ [count]: rate });
    }
  }

  protected selectAll(event: FocusEvent): void {
    (event.target as HTMLInputElement).select();
  }

  /** Enter moves down the table instead of submitting the form. */
  protected next(count: number, event: Event): void {
    event.preventDefault();
    const field = this.fields()[count]?.nativeElement.querySelector('input');
    if (field) {
      field.focus();
    } else {
      this.commit(count);
    }
  }

  protected paste(start: number, event: ClipboardEvent): void {
    const rates = parsePastedRates(event.clipboardData?.getData('text') ?? '', {
      start,
      maxInstallments: this.maxInstallments(),
      isDebit: this.isDebit(),
    });

    if (rates) {
      event.preventDefault();
      this.ratesChanged.emit({ ...rates });
    }
  }
}
