import { CardBrand, PaymentFee } from '../interfaces/payment-method.interface';
import { CARD_BRANDS } from './payment-method-form.util';

/** Percent by installment count (`{ 1: 3.15, 2: 5.39 }`); a count without a rate is absent. */
export type Rates = Readonly<Record<number, number>>;

/**
 * Brands that share one table of acquirer rates. It only exists on screen: the API keeps one fee per
 * brand and installment count. With no brands it stands for every brand not in another group.
 */
export interface RateGroup {
  brands: CardBrand[];
  rates: Rates;
}

export type RateGroupIssue = 'brandsRequired' | 'percentageTooHigh';

const byCatalogOrder = (a: CardBrand, b: CardBrand): number => CARD_BRANDS.indexOf(a) - CARD_BRANDS.indexOf(b);

/** What the table holds: a plain acquirer percentage for an exact count. The rest are "other fees". */
export const isTableFee = (fee: PaymentFee): boolean =>
  fee.type === 'acquirer' && fee.valueType === 'percentage' && fee.installments !== null && !fee.description;

/**
 * The saved fees as groups: brands with the same rates come together. Every accepted brand is in one,
 * even without rates, because the groups are also where the accepted brands are chosen.
 */
export function toRateGroups(fees: readonly PaymentFee[], acceptedBrands: readonly CardBrand[]): RateGroup[] {
  const ratesOf = (brand: CardBrand | null): Rates =>
    Object.fromEntries(
      fees.filter(fee => isTableFee(fee) && fee.brand === brand).map(fee => [fee.installments, fee.value]),
    );
  const general = ratesOf(null);
  const used = fees.filter(isTableFee).flatMap(fee => fee.brand ?? []);
  const brands = [...new Set([...acceptedBrands, ...used])].sort(byCatalogOrder);

  const groups = new Map<string, RateGroup>();
  for (const brand of brands) {
    // With a closed list of brands there is no "every other brand" group: the general rates go into each.
    const rates = acceptedBrands.length ? { ...general, ...ratesOf(brand) } : ratesOf(brand);
    const signature = JSON.stringify(rates);
    const group = groups.get(signature);
    if (group) {
      group.brands.push(brand);
    } else {
      groups.set(signature, { brands: [brand], rates });
    }
  }

  return acceptedBrands.length ? [...groups.values()] : [...groups.values(), { brands: [], rates: general }];
}

/** One fee per brand and count of every group, up to the maximum of installments. */
export const toTableFees = (groups: readonly RateGroup[], maxInstallments: number): PaymentFee[] =>
  groups.flatMap(({ brands, rates }) =>
    (brands.length ? brands : [null]).flatMap(brand =>
      installmentCounts(maxInstallments)
        .filter(count => rates[count] !== undefined)
        .map(count => ({
          type: 'acquirer' as const,
          valueType: 'percentage' as const,
          value: rates[count],
          brand,
          installments: count,
          period: null,
          description: null,
        })),
    ),
  );

/** The brands of the groups; none (any brand) when a group stands for all the others. */
export const toAcceptedBrands = (groups: readonly RateGroup[]): CardBrand[] =>
  groups.some(group => !group.brands.length) ? [] : groups.flatMap(group => group.brands).sort(byCatalogOrder);

export const installmentCounts = (maxInstallments: number): number[] =>
  Array.from({ length: maxInstallments }, (_, index) => index + 1);

/** The first problem of each group. Only one may stand for "every other brand". */
export function rateGroupIssues(groups: readonly RateGroup[], maxInstallments: number): (RateGroupIssue | null)[] {
  const general = groups.filter(group => !group.brands.length).length;

  return groups.map(({ brands, rates }) => {
    if (!brands.length && general > 1) {
      return 'brandsRequired';
    }
    return installmentCounts(maxInstallments).some(count => rates[count] > 100) ? 'percentageTooHigh' : null;
  });
}

/** "3,15", "3.15" or "3,15 %" → 3.15; null for anything else, including empty. */
export function parseRate(text: string): number | null {
  const match = /^\s*(\d+(?:[.,]\d+)?)\s*%?\s*$/.exec(text);
  return match ? Math.round(Number(match[1].replace(',', '.')) * 10_000) / 10_000 : null;
}

const PASTE_TOKEN =
  /(?<count>\d{1,2})\s*x\b|(?<debit>d[ée]bito|debit)|(?<pix>pix)|(?<full>[àa]\s+vista|in full)|(?<free>gr[áa]tis|free)|(?<rate>\d+(?:[.,]\d+)?)/gi;

/**
 * Rates out of a pasted table. Lines named as acquirers publish them ("Débito", "Crédito à vista",
 * "2x"…) go to their own installment count; a bare column of numbers fills down from `start`. Null
 * when there is a single number: that is an ordinary paste.
 */
export function parsePastedRates(
  text: string,
  { start, maxInstallments, isDebit }: { start: number; maxInstallments: number; isDebit: boolean },
): Rates | null {
  const named: Record<number, number> = {};
  const bare: number[] = [];
  let hasNames = false;
  /** Count the next rate belongs to; null when its line is of another method. */
  let target: number | null = null;

  for (const { groups } of text.matchAll(PASTE_TOKEN)) {
    const { count, debit, pix, full, free, rate } = groups ?? {};
    if (count || debit || pix || full) {
      hasNames = true;
      target = count ? Number(count) : debit ? (isDebit ? 1 : null) : full && !isDebit ? 1 : null;
      continue;
    }

    const value = free ? 0 : parseRate(rate);
    if (value === null) {
      continue;
    }
    bare.push(value);
    if (target !== null) {
      named[target] = value;
      target = null;
    }
  }

  if (bare.length < 2 && !hasNames) {
    return null;
  }

  const rates = hasNames ? named : Object.fromEntries(bare.map((value, index) => [start + index, value]));
  return Object.fromEntries(
    Object.entries(rates).filter(([count]) => Number(count) >= 1 && Number(count) <= maxInstallments),
  );
}
