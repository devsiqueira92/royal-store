export interface NumberInputFormat {
  /** Digits after the point, filled from the right: 3, 1, 5 → 3.15. Null types freely, separator included. */
  decimals: number | null;
  allowNegative: boolean;
  /** An emptied field is 0 instead of null. */
  emptyIsZero: boolean;
}

export interface NumberInputState {
  text: string;
  value: number | null;
}

/** Beyond this a number loses its cents. */
const MAX_DIGITS = 15;

/** What the field shows for a value. */
export function formatNumberInput(value: unknown, decimals: number | null): string {
  if (value === null || value === undefined || value === '') {
    return '';
  }
  const number = Number(value);
  if (!Number.isFinite(number)) {
    return '';
  }
  return decimals === null ? String(number) : number.toFixed(decimals);
}

/**
 * The field after a key: `text` is what the browser left in it. A minus typed anywhere flips the sign.
 * `deleting` with nothing but zeros left over `previous` zero empties the field, otherwise backspace
 * would stop at "0.00" forever.
 */
export function readNumberInput(
  text: string,
  format: NumberInputFormat,
  { previous = null, deleting = false }: { previous?: number | null; deleting?: boolean } = {},
): NumberInputState {
  const { decimals, allowNegative, emptyIsZero } = format;

  if (decimals === null) {
    const value = parseFloat(text.replace(',', '.'));
    return { text, value: Number.isNaN(value) ? null : value };
  }

  const digits = text.replace(/\D/g, '');
  const minus = allowNegative && (text.match(/-/g)?.length ?? 0) % 2 === 1 ? '-' : '';
  const empty = !digits || (deleting && !previous && !Number(digits));

  if (empty && !emptyIsZero) {
    return { text: digits ? '' : minus, value: null };
  }

  const amount = Number(digits.replace(/^0+/, '').slice(0, MAX_DIGITS)) / 10 ** decimals;
  return { text: minus + amount.toFixed(decimals), value: minus && amount ? -amount : amount };
}

/** A whole number pasted as written ("12,5", "-3.15 %"), not digit by digit; null for anything else. */
export function readPastedNumber(text: string, { decimals, allowNegative }: NumberInputFormat): number | null {
  const match = /^\s*(-?)(\d+(?:[.,]\d+)?)\s*%?\s*$/.exec(text);
  if (!match || decimals === null) {
    return null;
  }
  const amount = Number(Number(match[2].replace(',', '.')).toFixed(decimals));
  return match[1] && allowNegative && amount ? -amount : amount;
}
