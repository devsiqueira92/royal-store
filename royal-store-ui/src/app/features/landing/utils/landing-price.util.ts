const localeOf = (lang: string): string => (lang === 'en' ? 'en-US' : 'pt-BR');

/** BRL for the landing language; whole amounts drop the cents ("R$ 119"). */
export function formatBrl(value: number, lang: string): string {
  const digits = Number.isInteger(value) ? 0 : 2;
  return new Intl.NumberFormat(localeOf(lang), {
    style: 'currency',
    currency: 'BRL',
    minimumFractionDigits: digits,
    maximumFractionDigits: digits,
  }).format(value);
}

/** BRL with cents, as the product screens show it ("R$ 49,90"). */
export function formatBrlCents(value: number, lang: string): string {
  return new Intl.NumberFormat(localeOf(lang), { style: 'currency', currency: 'BRL' }).format(
    value,
  );
}
