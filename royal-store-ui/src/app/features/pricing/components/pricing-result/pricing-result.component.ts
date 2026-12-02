import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { MessageModule } from 'primeng/message';
import {
  ExpenseMode,
  MethodProfit,
  PricingInput,
  PricingResult,
} from '../../interfaces/pricing.interface';
import { marginAtPrice, priceGap } from '../../utils/pricing.util';

interface BreakdownLine {
  labelKey: string;
  rate: number | null;
  amount: number;
  highlight?: boolean;
}

/**
 * The suggested price and where every cent of it goes.
 *
 * Presentational: it receives the computed result and only formats it.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-pricing-result',
  imports: [CurrencyPipe, DecimalPipe, TranslatePipe, MessageModule],
  templateUrl: './pricing-result.component.html',
  styleUrl: './pricing-result.component.scss',
})
export class PricingResultComponent {
  readonly pricingInput = input.required<PricingInput>();
  readonly result = input.required<PricingResult>();
  readonly methods = input<MethodProfit[]>([]);
  /** Price the product is sold for today, when known. */
  readonly currentPrice = input<number | null>(null);
  /** In `contribution` mode the fixed expenses are not in the price: the margin pays them. */
  readonly expenseMode = input<ExpenseMode>('revenue');
  /** Monthly fixed expenses and the revenue that covers them (contribution mode). */
  readonly fixedExpensesTotal = input(0);
  readonly breakEvenRevenue = input<number | null>(null);

  protected readonly isContribution = computed(() => this.expenseMode() === 'contribution');

  protected readonly lines = computed<BreakdownLine[]>(() => {
    const pricingInput = this.pricingInput();
    const result = this.result();
    const contribution = this.isContribution();

    const lines: BreakdownLine[] = [
      { labelKey: 'pricing.result.cost', rate: null, amount: pricingInput.cost },
      { labelKey: 'pricing.result.tax', rate: pricingInput.taxRate, amount: result.taxAmount },
      { labelKey: 'pricing.result.card', rate: pricingInput.cardRate, amount: result.cardAmount },
    ];

    // Contribution mode keeps fixed expenses out of the price: no 0% line to puzzle over.
    if (!contribution) {
      lines.push({
        labelKey: 'pricing.result.fixedExpenses',
        rate: pricingInput.fixedExpenseRate,
        amount: result.fixedExpenseAmount,
      });
    }

    lines.push(
      {
        labelKey: 'pricing.result.commission',
        rate: pricingInput.commissionRate,
        amount: result.commissionAmount,
      },
      {
        labelKey: contribution ? 'pricing.result.contribution' : 'pricing.result.profit',
        rate: pricingInput.marginRate,
        amount: result.profitAmount,
        highlight: true,
      },
    );

    return lines;
  });

  /** Net (or contribution) margin the product really yields at today's price. */
  protected readonly currentMargin = computed(() =>
    marginAtPrice(this.currentPrice(), this.pricingInput()),
  );

  protected readonly gap = computed(() =>
    this.result().error ? null : priceGap(this.currentPrice(), this.result().price),
  );
}
