import { PosProduct } from './pos-product.interface';

/**
 * The one product a search points at, for adding it straight to the cart: an exact barcode match
 * wins (a scanner types the whole code), else the only product the search found. Null when the
 * search is blank or ambiguous.
 *
 * @param found Products the API returned for `term`.
 * @param isComplete Whether `found` is everything the search finds. When false (more pages, or a
 * list of another search) only the barcode counts.
 */
export function singlePosMatch(
  found: readonly PosProduct[],
  term: string,
  isComplete: boolean,
): PosProduct | null {
  const text = term.trim().toLowerCase();
  if (!text) {
    return null;
  }

  const byBarcode = found.filter(
    product => product.barcode?.toLowerCase() === text,
  );
  if (byBarcode.length === 1) {
    return byBarcode[0];
  }

  return isComplete && found.length === 1 ? found[0] : null;
}
