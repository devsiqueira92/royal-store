/**
 * Count-up for already formatted figures ("R$ 1.234,56", "1.024", "12,5%"), locale-agnostic:
 * the digits are read as one whole number and written back into the target's own layout, from the
 * right, so currency, separators and decimals never change shape mid-count.
 */

/** Digits of a formatted figure as one whole number ("R$ 1.234,56" → 123456). */
export function digitsOf(formatted: string): number {
  const digits = formatted.replace(/\D/g, '');
  return digits ? Number(digits) : 0;
}

/**
 * Writes `value` into the digit slots of `template`, right to left. Leading slots it does not need
 * drop out with their separators, except a decimal part, which always keeps one digit before it
 * ("R$ 0,05", never "R$ 05"). A trailing group of three reads as thousands, not decimals.
 */
export function formatInto(template: string, value: number): string {
  const first = template.search(/\d/);
  if (first < 0) {
    return template;
  }
  const last = template.length - 1 - [...template].reverse().findIndex((char) => /\d/.test(char));
  const number = template.slice(first, last + 1);

  const decimals = number.match(/\D(\d+)$/)?.[1].length ?? 0;
  const minDigits = decimals > 0 && decimals !== 3 ? decimals + 1 : 1;
  const totalDigits = number.replace(/\D/g, '').length;
  const digits = String(Math.max(0, Math.round(value))).padStart(minDigits, '0').slice(-totalDigits);

  let written = '';
  let left = digits.length;
  for (let i = number.length - 1; i >= 0 && left > 0; i--) {
    const char = number[i];
    if (/\d/.test(char)) {
      written = digits[--left] + written;
    } else {
      written = char + written;
    }
  }
  return template.slice(0, first) + written + template.slice(last + 1);
}

/** The figure `progress` (0–1) of the way from `from` to `target`'s value, in `target`'s layout. */
export function countUpFrame(target: string, from: number, progress: number): string {
  if (progress >= 1) {
    return target;
  }
  const to = digitsOf(target);
  return formatInto(target, from + (to - from) * progress);
}

/** Fast start, soft landing. */
export const easeOutCubic = (t: number): number => 1 - (1 - t) ** 3;
