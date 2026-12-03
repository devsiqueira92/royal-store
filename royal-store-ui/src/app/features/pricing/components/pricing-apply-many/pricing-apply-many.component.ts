import { CurrencyPipe, DecimalPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  input,
  output,
  signal,
  viewChild,
  viewChildren,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { SkeletonModule } from 'primeng/skeleton';
import { TooltipModule } from 'primeng/tooltip';
import { PriceList } from '@app/features/price-list/interfaces/price-list.interface';
import { ProductDefaultPrice } from '@app/features/product/services/product.service';
import { NumberInputDirective } from '@app/shared/directives/number-input.directive';
import { SignedPercentPipe } from '@app/shared/pipes/signed-percent.pipe';
import { NumberInputFormat } from '@app/shared/utils/number-input.util';
import { PriceGap, PricingRow } from '../../interfaces/pricing.interface';
import { pricesByList } from '../../utils/list-prices.util';
import { marginAtPrice, priceGap } from '../../utils/pricing.util';

interface PriceLine {
  row: PricingRow;
  /** The suggestion until another price is typed; null while the field is empty. */
  price: number | null;
  edited: boolean;
  valid: boolean;
  margin: number | null;
  /** Where the current price stands against the new one. */
  gap: PriceGap | null;
}

/**
 * Confirms the new prices of several products at once. Each one starts at its suggestion and can be typed
 * over; the margins, and the price lists that would sell at a loss, follow. Presentational: the page saves.
 */
@Component({
  selector: 'app-pricing-apply-many',
  imports: [
    CurrencyPipe,
    DecimalPipe,
    FormsModule,
    TranslatePipe,
    ButtonModule,
    SkeletonModule,
    TooltipModule,
    NumberInputDirective,
    SignedPercentPipe,
  ],
  templateUrl: './pricing-apply-many.component.html',
  styleUrl: './pricing-apply-many.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PricingApplyManyComponent {
  /** Rows that can be priced; never empty. */
  readonly rows = input.required<readonly PricingRow[]>();
  readonly priceLists = input.required<readonly PriceList[]>();
  readonly listsLoading = input(false);
  readonly isContribution = input(false);
  readonly saving = input(false);

  readonly applied = output<ProductDefaultPrice[]>();
  readonly cancelled = output<void>();

  protected readonly format: NumberInputFormat = { decimals: 2, allowNegative: false, emptyIsZero: false };
  private readonly content = viewChild.required<ElementRef<HTMLElement>>('content');
  private readonly fields = viewChildren<ElementRef<HTMLInputElement>>('field');

  /** Prices typed over the suggestion, by product id. */
  private readonly edits = signal<ReadonlyMap<string, number | null>>(new Map());

  protected readonly lines = computed<PriceLine[]>(() => {
    const edits = this.edits();
    return this.rows().map(row => {
      const edit = edits.get(row.product.id);
      const price = edit === undefined ? row.result.price : edit;
      return {
        row,
        price,
        edited: price !== row.result.price,
        valid: price !== null && price > 0,
        margin: marginAtPrice(price, row.input),
        gap: priceGap(row.currentPrice, price ?? 0),
      };
    });
  });
  protected readonly hasInvalid = computed(() => this.lines().some(line => !line.valid));

  /** Each list that changes, with how many of the products it would sell below their costs. */
  protected readonly lists = computed(() => {
    const prices = this.lines().map(({ price, row }) => pricesByList(price ?? 0, this.priceLists(), row.input));
    return {
      updated: prices[0].updated.map(({ list }, index) => ({
        list,
        losses: prices.filter(({ updated }) => (updated[index].margin ?? 0) < 0).length,
      })),
      untouched: prices[0].untouched,
    };
  });

  /**
   * For when the dialog has opened. Focuses the content, not a price: a click on a field that already has the
   * focus drops its selection, and the digits typed would join the old ones. Someone already in a field keeps it.
   */
  focusContent(): void {
    const content = this.content().nativeElement;
    if (!content.contains(document.activeElement)) {
      content.focus();
    }
  }

  protected setPrice(productId: string, price: number | null): void {
    this.edits.update(edits => new Map(edits).set(productId, price));
  }

  protected resetPrice({ product, result }: PricingRow, index: number): void {
    this.setPrice(product.id, result.price);
    // The button that had the focus goes away with the edit.
    this.focusField(index);
  }

  protected focusField(index: number): void {
    this.fields()[index]?.nativeElement.focus();
  }

  protected selectAll(event: FocusEvent): void {
    (event.target as HTMLInputElement).select();
  }

  protected submit(): void {
    const invalid = this.lines().findIndex(line => !line.valid);
    if (invalid >= 0) {
      this.focusField(invalid);
      return;
    }
    this.applied.emit(this.lines().map(({ row, price }) => ({ productId: row.product.id, salePrice: price ?? 0 })));
  }
}
