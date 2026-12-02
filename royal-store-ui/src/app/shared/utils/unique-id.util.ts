let sequence = 0;

/**
 * Document-unique id for a field. `controlName` alone is not unique: a product's
 * SKU and each variant's SKU are all `sku`, so a `<label for>` would point at the
 * first one and every other field would have no accessible name.
 */
export function uniqueId(prefix: string): string {
  sequence += 1;
  return `${prefix}-${sequence}`;
}
