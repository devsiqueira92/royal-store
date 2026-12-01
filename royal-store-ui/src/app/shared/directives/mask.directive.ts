import { Directive, ElementRef, forwardRef, inject, input } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import {
  applyMask,
  MaskPattern,
  maskInputElement,
  resolveMask,
  unmask,
} from '@app/shared/utils/mask.util';

/**
 * Value accessor for an `<input>` that shows `appMask` (`9` = digit,
 * `A` = letter or digit, anything else = literal — or a function picking the
 * pattern from what was typed, like `documentMask`) while the form control
 * holds only what fills the slots — the field reads "12.ABC.345/01DE-35",
 * the control "12ABC34501DE35". Same masking as the zip code field
 * (`applyMask` / `maskInputElement`): letters are upper-cased, the caret
 * stays in place and separators never get in the way of backspace.
 *
 * Replaces Angular's default accessor on the element, so it is used together
 * with `formControlName` / `formControl`.
 */
@Directive({
  selector: 'input[appMask]',
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => MaskDirective),
      multi: true,
    },
  ],
  host: {
    '(input)': 'onInput()',
    '(blur)': 'onTouched()',
  },
})
export class MaskDirective implements ControlValueAccessor {
  readonly appMask = input.required<MaskPattern>();

  private readonly element = inject<ElementRef<HTMLInputElement>>(ElementRef)
    .nativeElement;

  private onChange: (value: string | null) => void = () => undefined;
  protected onTouched: () => void = () => undefined;

  writeValue(value: string | null | undefined): void {
    this.element.value = applyMask(value, resolveMask(this.appMask(), value));
  }

  registerOnChange(fn: (value: string | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.element.disabled = isDisabled;
  }

  protected onInput(): void {
    const mask = resolveMask(this.appMask(), this.element.value);
    const masked = maskInputElement(this.element, mask);
    this.onChange(unmask(masked) || null);
  }
}
