import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { onlyAlphanumeric } from '@app/shared/utils/mask.util';

const CNPJ_FORMAT = /^[0-9A-Z]{12}\d{2}$/;
const FIRST_WEIGHTS = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
const SECOND_WEIGHTS = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

/**
 * Alphanumeric CNPJ (Receita Federal, IN RFB 2.229/2024): 12 letters or
 * digits and 2 numeric check digits. Each character counts as its ASCII code
 * minus 48 ("0"–"9" → 0–9, "A" → 17 … "Z" → 42), then the usual modulo-11
 * check digits — so every purely numeric CNPJ stays valid.
 */
export function isValidCnpj(value: string | null | undefined): boolean {
  const cnpj = onlyAlphanumeric(value);
  if (!CNPJ_FORMAT.test(cnpj) || /^(.)\1+$/.test(cnpj)) {
    return false;
  }

  const first = checkDigit(cnpj.slice(0, 12), FIRST_WEIGHTS);
  const second = checkDigit(cnpj.slice(0, 12) + first, SECOND_WEIGHTS);
  return cnpj.endsWith(`${first}${second}`);
}

function checkDigit(base: string, weights: number[]): number {
  const sum = weights.reduce(
    (total, weight, index) => total + (base.charCodeAt(index) - 48) * weight,
    0,
  );
  const remainder = sum % 11;
  return remainder < 2 ? 0 : 11 - remainder;
}

/** `invalidCnpj` for a malformed CNPJ or wrong check digits. Empty passes: pair with `required`. */
export const cnpjValidator: ValidatorFn = (
  control: AbstractControl<string | null>,
): ValidationErrors | null =>
  !control.value || isValidCnpj(control.value) ? null : { invalidCnpj: true };
