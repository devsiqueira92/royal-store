import { Directive, ElementRef, forwardRef, inject, input } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import {
  formatNumberInput,
  NumberInputFormat,
  readNumberInput,
  readPastedNumber,
} from '@app/shared/utils/number-input.util';

/**
 * Value accessor for a text `<input>` that edits a number: the field shows formatted text while the
 * form control holds a number or null. See `NumberInputFormat` for how digits are entered.
 *
 * Replaces Angular's default accessor on the element, so it is used together with `formControlName` /
 * `formControl`.
 */
@Directive({
  selector: 'input[appNumberInput]',
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => NumberInputDirective),
      multi: true,
    },
  ],
  host: {
    '(input)': 'onInput($event)',
    '(paste)': 'onPaste($event)',
    '(blur)': 'onBlur()',
  },
})
export class NumberInputDirective implements ControlValueAccessor {
  readonly appNumberInput = input.required<NumberInputFormat>();

  private readonly element = inject<ElementRef<HTMLInputElement>>(ElementRef).nativeElement;
  private value: number | null = null;

  private onChange: (value: number | null) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  writeValue(value: unknown): void {
    const text = formatNumberInput(value, this.appNumberInput().decimals);
    this.value = text === '' ? null : Number(value);
    this.element.value = text;
  }

  registerOnChange(fn: (value: number | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.element.disabled = isDisabled;
  }

  protected onInput(event: Event): void {
    const deleting = (event as InputEvent).inputType?.startsWith('delete') ?? false;
    const { text, value } = readNumberInput(this.element.value, this.appNumberInput(), {
      previous: this.value,
      deleting,
    });

    // Rewriting the same text would move the caret while typing freely.
    if (this.element.value !== text) {
      this.element.value = text;
    }
    this.emit(value);
  }

  protected onPaste(event: ClipboardEvent): void {
    const value = readPastedNumber(event.clipboardData?.getData('text') ?? '', this.appNumberInput());
    if (value === null) {
      return;
    }

    event.preventDefault();
    this.element.value = formatNumberInput(value, this.appNumberInput().decimals);
    this.emit(value);
  }

  /** A lone "-" or "-0.00" is not a value: shows what the control really holds. */
  protected onBlur(): void {
    const { decimals } = this.appNumberInput();
    if (decimals !== null) {
      this.element.value = formatNumberInput(this.value, decimals);
    }
    this.onTouched();
  }

  private emit(value: number | null): void {
    this.value = value;
    this.onChange(value);
  }
}
