import { FISCAL_OPERATIONS, IbsCbsRule } from '../interfaces/ibs-cbs.interface';

/** From 2 to 8 digits, with or without the usual dots. */
export const NCM_PREFIX_PATTERN = /^\s*(?:\d\.?){1,7}\d\s*$/;

export const ncmDigits = (value: string | null | undefined): string | null =>
  value?.replace(/\D/g, '') || null;

/** `61091000` → `6109.10.00`, and the same for the beginning of one. */
export const formatNcm = (digits: string): string =>
  [digits.slice(0, 4), digits.slice(4, 6), digits.slice(6)].filter(Boolean).join('.');

/** By operation and, in each, in the order the API tries them: the first that fits a product applies.
 * Same criterion as `IbsCbsRule.MostSpecific`. */
export const inOrderOfUse = (rules: readonly IbsCbsRule[]): IbsCbsRule[] =>
  [...rules].sort(
    (a, b) =>
      FISCAL_OPERATIONS.indexOf(a.operation) - FISCAL_OPERATIONS.indexOf(b.operation) ||
      (b.ncmPrefix?.length ?? 0) - (a.ncmPrefix?.length ?? 0) ||
      Number(!!b.taxProfileTemplateId) - Number(!!a.taxProfileTemplateId) ||
      (a.ncmPrefix ?? '').localeCompare(b.ncmPrefix ?? ''),
  );

/** With it every sale has a treatment; without it, a product no other rule covers is sold with none. */
export const hasGeneralSaleRule = (rules: readonly IbsCbsRule[]): boolean =>
  rules.some(rule => rule.operation === 'sale' && !rule.ncmPrefix && !rule.taxProfileTemplateId);
