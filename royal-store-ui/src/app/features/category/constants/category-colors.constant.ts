export const CATEGORY_COLOR_PALETTE: readonly string[] = [
  'var(--p-violet-600)',
  'var(--p-teal-600)',
  'var(--p-orange-700)',
  'var(--p-rose-600)',
  'var(--p-slate-600)',
  'var(--p-blue-600)',
];

/** Translation key naming each palette color, for screen readers and tooltips. */
export const CATEGORY_COLOR_NAMES: Readonly<Record<string, string>> = {
  'var(--p-violet-600)': 'category.colors.violet',
  'var(--p-teal-600)': 'category.colors.teal',
  'var(--p-orange-700)': 'category.colors.orange',
  'var(--p-rose-600)': 'category.colors.rose',
  'var(--p-slate-600)': 'category.colors.slate',
  'var(--p-blue-600)': 'category.colors.blue',
};
