/** SKU helpers: build a readable, collision-resistant reference code for a product. */

const PREFIX_LENGTH = 3;
const SUFFIX_LENGTH = 4;
// No 0/O or 1/I, so the code reads back unambiguously from a label.
const SUFFIX_ALPHABET = 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789';

/** Upper-case, accents stripped, letters and digits only. */
function normalize(value: string | null | undefined): string {
  return (value ?? '')
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .toUpperCase()
    .replace(/[^A-Z0-9]/g, '');
}

function randomSuffix(random: () => number): string {
  let suffix = '';
  for (let i = 0; i < SUFFIX_LENGTH; i++) {
    suffix += SUFFIX_ALPHABET[Math.floor(random() * SUFFIX_ALPHABET.length)];
  }
  return suffix;
}

/**
 * `CAT-XXXX`: the first three characters of the category name and a random suffix that keeps
 * the products of one category apart (SKUs are unique per store). Short enough for the
 * variants' `-1`, `-2`… to fit in the 50-character limit.
 */
export function generateSku(
  categoryName: string | null | undefined,
  random: () => number = Math.random,
): string {
  return [normalize(categoryName).slice(0, PREFIX_LENGTH), randomSuffix(random)]
    .filter(Boolean)
    .join('-');
}
