/** Digit slot in a mask pattern; any other character is a literal. */
const DIGIT_SLOT = '9';

export const ZIP_CODE_MASK = '99999-999';

export function onlyDigits(value: string | null | undefined): string {
  return value?.replace(/\D/g, '') ?? '';
}

/**
 * Formats `value` with `mask` (`9` = digit, anything else = literal).
 * Non-digits typed by the user are dropped, extra digits are cut off and
 * literals are only written once a digit follows them, so backspace over a
 * separator never gets stuck: `applyMask('12345', '99999-999') === '12345'`.
 */
export function applyMask(value: string | null | undefined, mask: string): string {
  const digits = onlyDigits(value);
  let result = '';
  let digitIndex = 0;

  for (const slot of mask) {
    if (digitIndex >= digits.length) {
      break;
    }
    if (slot === DIGIT_SLOT) {
      result += digits[digitIndex++];
    } else {
      result += slot;
    }
  }

  return result;
}

/**
 * Where the caret belongs in `masked` so that it stays right after the same
 * digit it followed before masking (`digitsBeforeCaret` digits to its left).
 */
export function maskedCaretPosition(
  masked: string,
  digitsBeforeCaret: number,
): number {
  if (digitsBeforeCaret <= 0) {
    return 0;
  }

  let seen = 0;
  for (let index = 0; index < masked.length; index++) {
    if (/\d/.test(masked[index]) && ++seen === digitsBeforeCaret) {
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
    const digitsBeforeCaret = onlyDigits(raw.slice(0, caret)).length;
    input.value = masked;
    const position = maskedCaretPosition(masked, digitsBeforeCaret);
    input.setSelectionRange(position, position);
  }

  return masked;
}
