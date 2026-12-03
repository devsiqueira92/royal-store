import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, linkedSignal, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { SelectButtonModule } from 'primeng/selectbutton';
import { CardBrandIconComponent } from '@app/features/payment-method/components/card-brand-icon/card-brand-icon.component';
import { CardBrand, PaymentMethod } from '@app/features/payment-method/interfaces/payment-method.interface';
import { CARD_BRAND_LABELS } from '@app/features/payment-method/utils/payment-method-form.util';
import { paymentMethodIcon } from '@app/features/sale/interfaces/payment-method-option.const';
import { uniqueId } from '@app/shared/utils/unique-id.util';
import { PricingInput } from '../../interfaces/pricing.interface';
import { FeeTermsPipe } from '../../pipes/fee-terms.pipe';
import { brandTermsOf, simulateSale, usualInstallmentsOf } from '../../utils/payment-cost.util';

type PriceSource = 'suggested' | 'current';

/**
 * What the registered fees take from one product. Every installment count of the chosen method is a small
 * tile, so 24 of them still fit at a glance; the chosen one is explained line by line. Presentational.
 */
@Component({
  selector: 'app-pricing-simulator',
  imports: [
    CurrencyPipe,
    DecimalPipe,
    FormsModule,
    TranslatePipe,
    SelectButtonModule,
    CardBrandIconComponent,
    FeeTermsPipe,
  ],
  templateUrl: './pricing-simulator.component.html',
  styleUrl: './pricing-simulator.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PricingSimulatorComponent {
  readonly methods = input.required<readonly PaymentMethod[]>();
  /** Usual installments by method id: the count each method opens on. */
  readonly usual = input.required<Readonly<Record<string, number>>>();
  readonly pricingInput = input.required<PricingInput>();
  /** Null when the product could not be priced. */
  readonly suggestedPrice = input<number | null>(null);
  /** Price the product is sold for today, when known. */
  readonly currentPrice = input<number | null>(null);
  /** The margin still has to pay the fixed expenses, so it is not called profit. */
  readonly isContribution = input(false);

  protected readonly uid = uniqueId('simulator');
  protected readonly iconOf = paymentMethodIcon;
  protected readonly brandLabels: Readonly<Partial<Record<CardBrand, string>>> = CARD_BRAND_LABELS;

  // -- price -------------------------------------------------------------------

  protected readonly priceOptions: { labelKey: string; value: PriceSource }[] = [
    { labelKey: 'pricing.simulator.suggested', value: 'suggested' },
    { labelKey: 'pricing.simulator.current', value: 'current' },
  ];
  protected readonly priceSource = signal<PriceSource>('suggested');
  protected readonly canChoosePrice = computed(() => !!this.suggestedPrice() && !!this.currentPrice());
  private readonly price = computed(() => {
    const [suggested, current] = [this.suggestedPrice(), this.currentPrice()];
    return (this.priceSource() === 'current' ? (current ?? suggested) : (suggested ?? current)) ?? 0;
  });

  // -- method, brands and installments -----------------------------------------

  /** Opens on the first method that has fees. */
  protected readonly method = linkedSignal<readonly PaymentMethod[], PaymentMethod | null>({
    source: this.methods,
    computation: (methods, previous) =>
      methods.find(method => method.id === previous?.value?.id) ??
      methods.find(method => method.fees.length > 0) ??
      methods[0] ??
      null,
  });

  protected readonly groups = computed(() => {
    const method = this.method();
    return method ? brandTermsOf(method) : [];
  });
  protected readonly groupIndex = linkedSignal({ source: this.method, computation: () => 0 });
  protected readonly installments = linkedSignal({
    source: this.method,
    computation: method => (method ? usualInstallmentsOf(method, this.usual()) : 1),
  });

  /** One sale per installment count, with the chosen brands. */
  protected readonly sales = computed(() => {
    const method = this.method();
    const group = this.groups()[this.groupIndex()];
    if (!method || !group || this.price() <= 0) {
      return [];
    }

    const sales = group.terms.map((terms, index) => ({
      count: index + 1,
      terms,
      ...simulateSale(this.price(), this.pricingInput(), method, terms),
    }));
    const highest = Math.max(...sales.map(sale => sale.fee));
    return sales.map(sale => ({ ...sale, weight: highest > 0 ? sale.fee / highest : 0 }));
  });

  /** Without fees every count is the same: there is nothing to choose. */
  protected readonly showCounts = computed(
    () => this.sales().length > 1 && this.sales().some(sale => sale.fee > 0),
  );
  protected readonly chosen = computed(() => this.sales()[this.installments() - 1] ?? null);

  /** First count from which every sale loses money; null when the longest one does not. */
  protected readonly lossFrom = computed(() => {
    const sales = this.sales();
    const lastGood = sales.map(sale => sale.profit >= 0).lastIndexOf(true);
    return lastGood < sales.length - 1 ? lastGood + 2 : null;
  });
}
