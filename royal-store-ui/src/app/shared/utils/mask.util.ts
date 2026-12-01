/**
 * Slots in a mask pattern; any other character is a literal.
 * - `9`: a digit
 * - `A`: a letter or a digit (letters are upper-cased)
 */
const SLOTS: Readonly<Record<string, RegExp>> = {
  '9': /\d/,
  A: /[0-9A-Z]/,
};

export const ZIP_CODE_MASK = '99999-999';

/**
 * Alphanumeric CNPJ (Receita Federal, IN RFB 2.229/2024): 12 letters or
 * digits followed by 2 numeric check digits. Purely numeric CNPJs still fit.
 */
export const CNPJ_MASK = 'AA.AAA.AAA/AAAA-99';

export const CPF_MASK = '999.999.999-99';

const CPF_LENGTH = 11;

/**
 * A fixed pattern, or one picked from what was typed so far (letters and
 * digits, upper-cased) — e.g. `documentMask`.
 */
export type MaskPattern = string | ((typed: string) => string);

export function resolveMask(
  mask: MaskPattern,
  value: string | null | undefined,
): string {
  return typeof mask === 'string' ? mask : mask(onlyAlphanumeric(value));
}

/** Landline: DDD + 8 digits. */
export const LANDLINE_PHONE_MASK = '(99) 9999-9999';

/** Mobile: DDD + 9 digits. */
export const MOBILE_PHONE_MASK = '(99) 99999-9999';

const LANDLINE_PHONE_LENGTH = 10;

/**
 * Brazilian phone, from what was typed: the landline mask up to 10 digits,
 * the mobile one from the 11th — so "(11) 3456-7890" grows into
 * "(11) 93456-7890" as the last digit is typed.
 */
export function phoneMask(typed: string): string {
  return onlyDigits(typed).length > LANDLINE_PHONE_LENGTH
    ? MOBILE_PHONE_MASK
    : LANDLINE_PHONE_MASK;
}

/**
 * CPF or CNPJ, from what was typed: up to 11 digits it reads as a CPF; a
 * 12th character, or any letter (alphanumeric CNPJ), switches to CNPJ.
 */
export function documentMask(typed: string): string {
  return typed.length > CPF_LENGTH || /[A-Z]/.test(typed) ? CNPJ_MASK : CPF_MASK;
}

export function onlyDigits(value: string | null | undefined): string {
  return value?.replace(/\D/g, '') ?? '';
}

/** Upper-cased letters and digits only: what a mask's slots can hold. */
export function onlyAlphanumeric(value: string | null | undefined): string {
  return value?.toUpperCase().replace(/[^0-9A-Z]/g, '') ?? '';
}

/**
 * Formats `value` with `mask` (see `SLOTS`). Characters a slot doesn't accept
 * (a letter where a digit goes, punctuation, …) are dropped, extra ones are
 * cut off and literals are only written once a slot after them is filled, so
 * backspace over a separator never gets stuck:
 * `applyMask('12345', '99999-999') === '12345'`.
 */
export function applyMask(value: string | null | undefined, mask: string): string {
  const chars = onlyAlphanumeric(value);
  let result = '';
  let filledLength = 0;
  let charIndex = 0;

  for (const slot of mask) {
    const accepts = SLOTS[slot];
    if (!accepts) {
      result += slot;
      continue;
    }

    while (charIndex < chars.length && !accepts.test(chars[charIndex])) {
      charIndex++;
    }
    if (charIndex >= chars.length) {
      break;
    }

    result += chars[charIndex++];
    filledLength = result.length;
  }

  return result.slice(0, filledLength);
}

/** The characters `masked` holds in its slots, without the literals. */
export function unmask(masked: string | null | undefined): string {
  return onlyAlphanumeric(masked);
}

/**
 * Where the caret belongs in `masked` so that it stays right after the same
 * character it followed before masking (`slotsBeforeCaret` filled slots to
 * its left).
 */
export function maskedCaretPosition(
  masked: string,
  slotsBeforeCaret: number,
): number {
  if (slotsBeforeCaret <= 0) {
    return 0;
  }

  let seen = 0;
  for (let index = 0; index < masked.length; index++) {
    if (/[0-9A-Z]/.test(masked[index]) && ++seen === slotsBeforeCaret) {
      return index + 1;
    }
  }

  return masked.length;
}

/**
 * Masks an `<input>` in place on each `input` event, keeping the caret where
 * the user was typing. Returns the masked value for the form control.
 */
export function maskInputElement(input: HTMLInputElement, mask: string): string {
  const raw = input.value;
  const masked = applyMask(raw, mask);

  if (masked !== raw) {
    const caret = input.selectionStart ?? raw.length;
    // Masking the text before the caret tells how many of its characters
    // survive, so a rejected one doesn't push the caret forward.
    const slotsBeforeCaret = unmask(applyMask(raw.slice(0, caret), mask)).length;
    input.value = masked;
    const position = maskedCaretPosition(masked, slotsBeforeCaret);
    input.setSelectionRange(position, position);
  }

  return masked;
}
