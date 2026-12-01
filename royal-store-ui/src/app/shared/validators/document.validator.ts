import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { onlyAlphanumeric } from '@app/shared/utils/mask.util';
import { isValidCnpj } from './cnpj.validator';

const CPF_LENGTH = 11;
const CNPJ_LENGTH = 14;

/** 11 digits with both modulo-11 check digits; repeated digits ("111…") are rejected. */
export function isValidCpf(value: string | null | undefined): boolean {
  const cpf = onlyAlphanumeric(value);
  if (!/^\d{11}$/.test(cpf) || /^(\d)\1+$/.test(cpf)) {
    return false;
  }

  const checkDigit = (length: number): number => {
    let sum = 0;
    for (let index = 0; index < length; index++) {
      sum += Number(cpf[index]) * (length + 1 - index);
    }
    const remainder = sum % 11;
    return remainder < 2 ? 0 : 11 - remainder;
  };

  return checkDigit(9) === Number(cpf[9]) && checkDigit(10) === Number(cpf[10]);
}

/**
 * CPF (11 digits) or CNPJ (14 characters, alphanumeric format included) —
 * same rule as the API's `DocumentValidator`.
 */
export function isValidDocument(value: string | null | undefined): boolean {
  const document = onlyAlphanumeric(value);
  switch (document.length) {
    case CPF_LENGTH:
      return isValidCpf(document);
    case CNPJ_LENGTH:
      return isValidCnpj(document);
    default:
      return false;
  }
}

/** `invalidDocument` for anything but a valid CPF or CNPJ. Empty passes: pair with `required`. */
export const documentValidator: ValidatorFn = (
  control: AbstractControl<string | null>,
): ValidationErrors | null =>
  !control.value || isValidDocument(control.value) ? null : { invalidDocument: true };
