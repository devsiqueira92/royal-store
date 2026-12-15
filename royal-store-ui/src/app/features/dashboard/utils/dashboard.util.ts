/**
 * Categorical series slots of the dashboard, in fixed order (never cycled). The order was run through
 * the data-viz palette validator in both themes (light on #ffffff, dark on #18181b): every adjacent
 * pair clears the colour-vision-deficiency and normal-vision floors and 3:1 contrast. A sixth series
 * is never a new hue — it folds into "Others" (`OTHERS_COLOR`). Values live in the page stylesheet as
 * `--dash-s1..5`, so light/dark swap in one place.
 */
export const SERIES_SLOTS = 5;

export const seriesColor = (index: number): string =>
  index < SERIES_SLOTS ? `var(--dash-s${index + 1})` : OTHERS_COLOR;

export const OTHERS_COLOR = 'var(--dash-others)';

export type DeltaDirection = 'up' | 'down' | 'flat';

export interface Delta {
  /** Relative change in %, or null when the base is zero (no meaningful ratio). */
  readonly percentage: number | null;
  readonly direction: DeltaDirection;
}

/** Change of `current` against `previous`; under 0.05% counts as flat. */
export const deltaOf = (current: number, previous: number): Delta => {
  if (previous === 0) {
    return { percentage: null, direction: current > 0 ? 'up' : 'flat' };
  }

  const percentage = ((current - previous) / Math.abs(previous)) * 100;
  const direction: DeltaDirection =
    Math.abs(percentage) < 0.05 ? 'flat' : percentage > 0 ? 'up' : 'down';

  return { percentage, direction };
};

/** `12.4k` / `1.2M` for axis ticks and tight labels — full values go in tooltips and tables. */
export const compactNumber = (value: number): string => {
  const abs = Math.abs(value);
  if (abs >= 1_000_000) {
    return `${(value / 1_000_000).toFixed(1).replace(/\.0$/, '')}M`;
  }
  if (abs >= 1_000) {
    return `${(value / 1_000).toFixed(1).replace(/\.0$/, '')}k`;
  }
  return `${Math.round(value)}`;
};

/** `2026-11` → `Date` on the 1st, local. */
export const monthToDate = (month: string): Date => {
  const [year, monthIndex] = month.split('-').map(Number);
  return new Date(year, monthIndex - 1, 1);
};

/** Local `Date` → `2026-11`. */
export const dateToMonth = (date: Date): string =>
  `${date.getFullYear()}-${`${date.getMonth() + 1}`.padStart(2, '0')}`;

/** `2026-11` → `nov. de 2026` / `Nov 2026`, in the UI language (the app LOCALE_ID is fixed). */
export const monthLabel = (month: string, lang: string, style: 'short' | 'long' = 'short'): string =>
  new Intl.DateTimeFormat(lang === 'en' ? 'en-US' : 'pt-BR', { month: style, year: 'numeric' }).format(
    monthToDate(month),
  );

/** "Nice" upper bound for an axis: 1, 2, 2.5 or 5 × 10ⁿ at or above `max`. */
export const niceCeiling = (max: number): number => {
  if (max <= 0) {
    return 1;
  }
  const exponent = 10 ** Math.floor(Math.log10(max));
  const step = [1, 2, 2.5, 5, 10].find(m => m * exponent >= max) ?? 10;
  return step * exponent;
};

/** Whole days from today (local calendar) to a plain `yyyy-MM-dd` date; negative when past. */
export function daysUntil(isoDate: string, today: Date = new Date()): number {
  const [y, m, d] = isoDate.split('-').map(Number);
  const due = Date.UTC(y, m - 1, d);
  const now = Date.UTC(today.getFullYear(), today.getMonth(), today.getDate());
  return Math.round((due - now) / 86_400_000);
}
