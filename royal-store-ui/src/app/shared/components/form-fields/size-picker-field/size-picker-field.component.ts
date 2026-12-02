import {
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
  linkedSignal,
} from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, UntypedFormGroup, Validators } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { startWith, switchMap } from 'rxjs';
import { Sizes } from '@app/features/product/enums/size.enum';
import { FormErrorComponent } from '../form-error/form-error.component';

type SizeSystem = 'letters' | 'numbers' | 'other';

interface SizeChip {
  readonly value: string;
  readonly labelKey?: string;
}

const LETTERS: readonly SizeChip[] = Object.values(Sizes).map(value => ({
  value,
  labelKey: `enum.sizes.${value}`,
}));
const numeric = (values: readonly number[]): readonly SizeChip[] =>
  values.map(n => ({ value: String(n) }));
const KIDS = numeric([1, 2, 3, 4, 6, 8, 10, 12, 14, 16]);
/** Adult sizes: even numbers 34–56. Odd sizes (e.g. footwear 35) go in "other". */
const ADULT = numeric(Array.from({ length: (56 - 34) / 2 + 1 }, (_, i) => 34 + i * 2));

/** Chips per system, one array per visual row (numbers: kids, then adult). */
const ROWS: Readonly<Record<Exclude<SizeSystem, 'other'>, readonly (readonly SizeChip[])[]>> = {
  letters: [LETTERS],
  numbers: [KIDS, ADULT],
};

const CHIPS: Readonly<Record<Exclude<SizeSystem, 'other'>, readonly SizeChip[]>> = {
  letters: ROWS.letters.flat(),
  numbers: ROWS.numbers.flat(),
};

const SYSTEMS: readonly SizeSystem[] = ['letters', 'numbers', 'other'];

const systemOf = (value: unknown): SizeSystem => {
  if (typeof value !== 'string' || !value) return 'letters';
  for (const system of ['letters', 'numbers'] as const) {
    if (CHIPS[system].some(chip => chip.value === value)) return system;
  }
  return 'other';
};

let nextId = 0;

/**
 * Size field as buttons instead of a dropdown: a segmented control picks the size
 * system (letters, numeric, other) and the sizes show as a radio group of chips.
 * Native radios give arrow-key navigation and screen-reader semantics for free.
 * "Other" takes free text (e.g. "38/39"), which also keeps legacy values editable.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-size-picker-field',
  imports: [TranslatePipe, FormErrorComponent],
  templateUrl: './size-picker-field.component.html',
  styleUrl: './size-picker-field.component.scss',
})
export class SizePickerFieldComponent {
  readonly parentForm = input.required<UntypedFormGroup>();
  readonly controlName = input.required<string>();
  readonly label = input<string>();

  protected readonly systems = SYSTEMS;
  protected readonly id = `size-picker-${nextId++}`;

  private readonly control = computed<AbstractControl>(
    () => this.parentForm().controls[this.controlName()],
  );

  protected readonly value = toSignal(
    toObservable(this.control).pipe(
      switchMap(control => control.valueChanges.pipe(startWith(control.value))),
    ),
  );

  protected readonly required = computed(() => this.control().hasValidator(Validators.required));

  /**
   * Follows the value (e.g. a duplicated variant) but never jumps away from the tab
   * the user is on while the value still belongs to it, or while typing in "other".
   */
  protected readonly system = linkedSignal<unknown, SizeSystem>({
    source: this.value,
    computation: (value, previous) => {
      const current = previous?.value;
      if (current === 'other') return 'other';
      if (current && CHIPS[current].some(chip => chip.value === value)) return current;
      return systemOf(value);
    },
  });

  protected readonly rows = computed(() => {
    const system = this.system();
    return system === 'other' ? [] : ROWS[system];
  });

  /** Free-text value shown in "other": only when it is not one of the chips. */
  protected readonly otherValue = computed(() => {
    const value = this.value();
    return typeof value === 'string' && systemOf(value) === 'other' ? value : '';
  });

  protected selectSystem(system: SizeSystem): void {
    this.system.set(system);
  }

  protected select(value: string): void {
    const control = this.control();
    control.setValue(value);
    control.markAsDirty();
    control.markAsTouched();
  }

  protected onOtherInput(event: Event): void {
    this.select((event.target as HTMLInputElement).value.trim());
  }

}
