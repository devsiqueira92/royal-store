import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  FormArray,
  FormControl,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
} from '@angular/forms';
import { merge, Subscription } from 'rxjs';
import { TranslatePipe } from '@ngx-translate/core';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputNumberFieldComponent } from '@app/shared/components/form-fields/input-number-field/input-number-field.component';
import { PriceListFacade } from '@app/features/price-list/facade/price-list.facade';
import { PriceList } from '@app/features/price-list/interfaces/price-list.interface';
import {
  ProductPrice,
  ProductPriceFormControls,
} from '../../interfaces/price-list.interface';
import { Product } from '../../interfaces/product.interface';
import { ProductFacade } from '../../facade/product.facade';
import { SignedPercentPipe } from '@app/shared/pipes/signed-percent.pipe';
import {
  applyPercentageRule,
  buildProductPriceGroup,
} from '../../utils/product-price-form.util';

type PriceGroup = FormGroup<ProductPriceFormControls>;

const roundCents = (value: number): number => Math.round(value * 100) / 100;

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-product-price-table',
  imports: [
    FormsModule,
    ReactiveFormsModule,
    TranslatePipe,
    InputNumberModule,
    InputNumberFieldComponent,
    SignedPercentPipe,
  ],
  templateUrl: './product-price-table.component.html',
  styleUrl: './product-price-table.component.scss',
})
export class ProductPriceTableComponent {
  private readonly priceListFacade = inject(PriceListFacade);
  protected readonly priceLists = toSignal(this.priceListFacade.priceLists$, {
    initialValue: [],
  });

  private readonly selectedProduct = toSignal(
    inject(ProductFacade).selectedProduct$,
    { initialValue: null as Product | null },
  );

  protected readonly pricedCount = computed(
    () =>
      this.priceLists().filter(entry => entry.discountPercentage !== null)
        .length,
  );
  /** The default-list price: hand-priced lists start at it, rule lists apply their % on top of their base. */
  readonly basePrice = input<number | null>(null);
  /** Product cost + composition: what each row's margin is measured against. */
  readonly costPrice = input<number | null>(null);
  /**
   * Bumped each time the profit margin is applied: from then on every row is derived from `basePrice`
   * through the lists' rules, saved prices included. 0 = saved prices win.
   */
  readonly repriceKey = input(0);
  /**
   * The product the form edits; null while creating. Saved prices are read only for that product, so a
   * form for a new item (the purchase's quick registration) never starts from another product's prices.
   */
  readonly productId = input<string | null>(null);

  /** The product form's `prices` array: this table fills it, the footer submits it. */
  readonly prices = input.required<FormArray<PriceGroup>>();

  protected readonly form = computed(
    () => new FormGroup({ prices: this.prices() }),
  );

  // Zoneless: FormArray mutations are invisible to change detection, so the
  // template renders from this signal. Every mutation goes through `syncPrices`.
  protected readonly groups = signal<PriceGroup[]>([]);

  /**
   * One profit-margin field per row, same rule as the form's: markup over cost + composition. Typing a
   * margin sets the row's price; a price typed (or a cost change) moves the margin. Kept apart from the
   * price rows, which are what gets submitted.
   */
  protected readonly marginControls = signal<FormControl<number | null>[]>([]);
  private priceChanges?: Subscription;

  constructor() {
    this.priceListFacade.loadPriceLists();

    effect(() => this.syncPrices());

    // A new cost (or composition) re-measures every row.
    effect(() => {
      this.costPrice();
      untracked(() => this.refreshMargins());
    });

    inject(DestroyRef).onDestroy(() => {
      this.priceChanges?.unsubscribe();
      this.prices().clear();
    });
  }

  private syncPrices(): void {
    const lists = this.priceLists();
    this.basePrice();
    // Once the margin was applied, the saved prices give way to the rules.
    const product = this.selectedProduct();
    const saved =
      this.repriceKey() > 0 || !product || product.id !== this.productId() ? [] : (product.prices ?? []);
    const array = this.prices();

    untracked(() => {
      array.clear();
      lists.forEach(list => {
        const savedPrice = saved.find(p => p.priceListId === list.id);
        array.push(
          buildProductPriceGroup(
            list.id,
            savedPrice ? savedPrice.salePrice : this.suggestedPrice(list, saved),
          ),
        );
      });
      this.groups.set([...array.controls]);
      this.marginControls.set(array.controls.map(() => new FormControl<number | null>(null)));
      this.refreshMargins();

      // Any price typed moves its margin; the default row also moves the rows that fall back to it.
      this.priceChanges?.unsubscribe();
      this.priceChanges = merge(...array.controls.map(group => group.controls.salePrice.valueChanges))
        .subscribe(() => this.refreshMargins());
    });
  }

  /** Sale price = (cost + composition) × (1 + margin %), on this row only. */
  protected onMarginBlur(index: number): void {
    const percent = this.marginControls()[index]?.value;
    const cost = this.costPrice();
    if (percent == null || cost == null || cost <= 0) {
      return;
    }
    this.groups()[index]?.controls.salePrice.setValue(roundCents(cost * (1 + percent / 100)));
  }

  /** Whole percent, like the form's margin; empty without a cost or a price. */
  private refreshMargins(): void {
    const lists = this.priceLists();
    const controls = this.marginControls();
    this.groups().forEach((group, index) => {
      const list = lists[index];
      const margin = list ? this.margin(group, list) : null;
      controls[index]?.setValue(margin === null ? null : Math.round(margin), { emitEvent: false });
    });
  }

  /**
   * What a list's price starts at when the product has none saved on it. A hand-priced list starts
   * at the base (default-list) price; a list with a rule applies it to its base list's price — the product's saved price
   * there, else that list's own starting price. Same formula as the API's `PriceList.SuggestPrice`:
   * `base × (1 + percentage ÷ 100)`, so −5 is 5% off and +8 is 8% more.
   */
  private suggestedPrice(
    list: PriceList,
    saved: ProductPrice[],
    depth = 0,
  ): number | null {
    const cost = this.basePrice();
    if (list.discountPercentage === null || list.basePriceListId === null) {
      return cost;
    }

    const base = this.priceLists().find(l => l.id === list.basePriceListId);
    const basePrice =
      saved.find(p => p.priceListId === list.basePriceListId)?.salePrice ??
      (base && depth < this.priceLists().length
        ? this.suggestedPrice(base, saved, depth + 1)
        : cost);
    if (basePrice === null) return null;

    return applyPercentageRule(basePrice, list.discountPercentage);
  }

  protected effectiveSalePrice(
    group: PriceGroup,
    list: PriceList,
  ): number | null {
    const own = group.controls.salePrice.value;
    if (own !== null || list.isDefault) return own;
    const defaultIndex = this.priceLists().findIndex(l => l.isDefault);
    return this.groups()[defaultIndex]?.controls.salePrice.value ?? null;
  }

  protected usesDefault(group: PriceGroup, list: PriceList): boolean {
    return !list.isDefault && group.controls.salePrice.value === null;
  }

  /** Markup over cost + composition, like the form's profit margin: (price − cost) ÷ cost. */
  protected margin(group: PriceGroup, list: PriceList): number | null {
    const sale = this.effectiveSalePrice(group, list);
    const cost = this.costPrice();
    if (sale === null || sale <= 0 || cost === null || cost <= 0) return null;
    return ((sale - cost) / cost) * 100;
  }
}
