import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { onlyDigits } from '@app/shared/utils/mask.util';

/**
 * Brazilian phone with DDD: a landline "(11) 3456-7890" (10 digits) or a
 * mobile "(11) 93456-7890" (11 digits, the number starting with 9). The DDD
 * has no zero (11–99).
 */
export function isValidPhone(value: string | null | undefined): boolean {
  const digits = onlyDigits(value);
  return /^[1-9]{2}\d{8}$/.test(digits) || /^[1-9]{2}9\d{8}$/.test(digits);
}

/** `invalidPhone` for anything but a valid landline or mobile. Empty passes: pair with `required`. */
export const phoneValidator: ValidatorFn = (
  control: AbstractControl<string | null>,
): ValidationErrors | null =>
  !control.value || isValidPhone(control.value) ? null : { invalidPhone: true };
