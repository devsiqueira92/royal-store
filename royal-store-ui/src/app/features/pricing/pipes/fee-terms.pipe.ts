import { formatCurrency, formatNumber } from '@angular/common';
import { DEFAULT_CURRENCY_CODE, inject, LOCALE_ID, Pipe, PipeTransform } from '@angular/core';
import { FeeTerms } from '@app/features/payment-method/utils/payment-fees.util';

/** "6.12%", "R$0.40" or "6.12% + R$0.40"; "0%" without fees. */
@Pipe({ name: 'feeTerms' })
export class FeeTermsPipe implements PipeTransform {
  private readonly locale = inject(LOCALE_ID);
  private readonly currencyCode = inject(DEFAULT_CURRENCY_CODE);

  transform({ rate, fixed }: FeeTerms): string {
    const parts: string[] = [];
    if (rate > 0 || fixed === 0) {
      parts.push(`${formatNumber(rate * 100, this.locale, '1.0-2')}%`);
    }
    if (fixed > 0) {
      // The same symbol the currency pipe shows.
      parts.push(formatCurrency(fixed, this.locale, this.currencyCode === 'BRL' ? 'R$' : this.currencyCode));
    }
    return parts.join(' + ');
  }
}
