import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';
import {
  FormArray,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
} from '@angular/forms';
import { CurrencyPipe } from '@angular/common';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { TooltipModule } from 'primeng/tooltip';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { startWith, switchMap } from 'rxjs';
import { FormLayoutComponent } from '@app/shared/components/layouts/form-layout/form-layout.component';
import { InputNumberFieldComponent } from '@app/shared/components/form-fields/input-number-field/input-number-field.component';
import { SelectFieldComponent } from '@app/shared/components/form-fields/select-field/select-field.component';
import { Options } from '@app/shared/interceptors/options.interface';
import { CostCompositionFacade } from '@app/features/cost-composition/facade/cost-composition.facade';
import { CostCompositionSummary } from '@app/features/cost-composition/interfaces/cost-composition.interface';
import { ProductPriceTableComponent } from '../product-price-table/product-price-table.component';
import {
  ProductFormControls,
  ProductVariantFormControls,
} from '../../interfaces/product.interface';

const roundCents = (value: number): number => Math.round(value * 100) / 100;

@Component({
  selector: 'app-product-pricing',
  imports: [
    ReactiveFormsModule,
    TranslatePipe,
    CurrencyPipe,
    TooltipModule,
    FormLayoutComponent,
    InputNumberFieldComponent,
    SelectFieldComponent,
    ProductPriceTableComponent,
  ],
  templateUrl: './product-pricing.component.html',
  styleUrl: './product-pricing.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProductPricingComponent {
  private readonly costCompositionFacade = inject(CostCompositionFacade);
  private readonly translate = inject(TranslateService);
  // Native Intl, not `new CurrencyPipe('pt-BR')`: the pipe needs Angular's pt-BR
  // locale data registered (the app runs on en-US), otherwise it throws NG0701.
  private readonly currency = new Intl.NumberFormat('pt-BR', {
    style: 'currency',
    currency: 'BRL',
  });

  formGroup = input.required<FormGroup<ProductFormControls>>();
  variants = input.required<FormArray<FormGroup<ProductVariantFormControls>>>();

  protected readonly showPriceTable = signal(false);

  /**
   * Bumped each time the profit margin is applied: the price table then reprices every list from the
   * new price (margin, then each list's discount/surcharge). Back to 0 when another product loads.
   */
  protected readonly repriceKey = signal(0);

  protected togglePriceTable(): void {
    this.showPriceTable.update(v => !v);
  }

  private readonly costCompositions = toSignal(
    this.costCompositionFacade.costCompositions$,
    { initialValue: [] as CostCompositionSummary[] },
  );

  protected readonly costCompositionOptions = computed<Options[]>(() =>
    this.costCompositions().map(c => ({ code: c.id, description: c.name })),
  );

  protected readonly isLoadingCostCompositions = toSignal(
    this.costCompositionFacade.isLoading$,
    { initialValue: false },
  );

  // The product cost is a UI-only helper: the backend stores the total
  // (baseCostPrice) and the linked composition, so the product cost is
  // derived back as total minus the composition's total when a product loads.
  protected readonly productCost = new FormControl<number | null>(null);
  protected readonly profitMarginPercent = new FormControl<number | null>(0);
  protected readonly profitAmount = new FormControl<number | null>(null);

  protected readonly localFormGroup = new FormGroup({
    productCost: this.productCost,
    profitMarginPercent: this.profitMarginPercent,
    profitAmount: this.profitAmount,
  });

  readonly basePrice = toSignal(
    toObservable(this.formGroup).pipe(
      switchMap(formGroup =>
        formGroup.controls.basePrice.valueChanges.pipe(
          startWith(formGroup.controls.basePrice.value),
        ),
      ),
    ),
    { initialValue: null as number | null },
  );

  readonly baseCostPrice = toSignal(
    toObservable(this.formGroup).pipe(
      switchMap(formGroup =>
        formGroup.controls.baseCostPrice.valueChanges.pipe(
          startWith(formGroup.controls.baseCostPrice.value),
        ),
      ),
    ),
    { initialValue: null as number | null },
  );

  /**
   * The cost comes from received purchases (074): it is their weighted average, shown read-only, and the
   * composition no longer adds to it (informative only). The API ignores a cost sent for such a product.
   */
  protected readonly costLocked = toSignal(
    toObservable(this.formGroup).pipe(
      switchMap(formGroup =>
        formGroup.controls.costFromPurchases.valueChanges.pipe(
          startWith(formGroup.controls.costFromPurchases.value),
        ),
      ),
    ),
    { initialValue: false },
  );

  private readonly costCompositionIdValue = toSignal(
    toObservable(this.formGroup).pipe(
      switchMap(formGroup =>
        formGroup.controls.costCompositionId.valueChanges.pipe(
          startWith(formGroup.controls.costCompositionId.value),
        ),
      ),
    ),
    { initialValue: null as string | null },
  );

  protected readonly selectedComposition = computed(
    () =>
      this.costCompositions().find(
        c => c.id === this.costCompositionIdValue(),
      ) ?? null,
  );

  /**
   * What the price is built on: the product cost (`baseCostPrice`, typed or the purchases' average) plus
   * the linked composition. The composition is never saved into the cost — inventory and cost of goods
   * sold carry the product cost only; the extras count when pricing.
   */
  protected readonly totalCost = computed(() =>
    roundCents((this.baseCostPrice() ?? 0) + (this.selectedComposition()?.totalValue ?? 0)),
  );

  protected readonly costTooltip = computed(() => {
    const format = (v: number): string => this.currency.format(v);
    const composition = this.selectedComposition();
    if (this.costLocked()) {
      const average = `${this.translate.instant('product.form.averageCost')}: ${format(this.baseCostPrice() ?? 0)}`;
      return composition ? `${average} + ${format(composition.totalValue)} (${composition.name})` : average;
    }
    const base = `${this.translate.instant('product.form.productCost')}: ${format(this.baseCostPrice() ?? 0)}`;
    return composition
      ? `${base} + ${format(composition.totalValue)} (${composition.name})`
      : base;
  });

  /** Sale price minus the product cost and the composition. */
  protected readonly approximateProfit = computed(() => {
    const price = this.basePrice();
    return price == null || this.baseCostPrice() == null ? null : roundCents(price - this.totalCost());
  });

  protected readonly productId = toSignal(
    toObservable(this.formGroup).pipe(
      switchMap(formGroup =>
        formGroup.controls.id.valueChanges.pipe(
          startWith(formGroup.controls.id.value),
        ),
      ),
    ),
    { initialValue: null as string | null },
  );

  // Rebuilt only when a different product loads: `formGroup().patchValue`
  // runs synchronously and this effect is scheduled afterwards, so reading
  // the control's live value here always sees the patched total regardless
  // of the patch's key order.
  private seededProductId: string | null | undefined = undefined;

  constructor() {
    this.costCompositionFacade.loadCostCompositions();

    this.profitAmount.disable({ emitEvent: false });

    // Typed through "Product cost" (a local control), never directly.
    effect(() => {
      this.formGroup().controls.baseCostPrice.disable({ emitEvent: false });
    });

    effect(() => {
      if (this.costLocked()) {
        this.productCost.disable({ emitEvent: false });
      } else {
        this.productCost.enable({ emitEvent: false });
      }
    });

    effect(() => {
      const id = this.productId();
      if (id === this.seededProductId) {
        return;
      }
      this.seededProductId = id;
      this.seedPricing();
    });

    // Keeps the % field and the read-only profit amount in sync whenever
    // price/cost/composition change through any other means (product load, blur
    // cascades) — never the other way around, to avoid fighting the user
    // while they type a new percentage. The margin is over cost + composition.
    effect(() => {
      const price = this.basePrice();
      const cost = this.baseCostPrice() == null ? null : this.totalCost();

      this.profitAmount.setValue(
        price == null || cost == null ? null : roundCents(price - cost),
        { emitEvent: false },
      );

      if (price == null || cost == null || cost === 0) {
        this.profitMarginPercent.setValue(null, { emitEvent: false });
        return;
      }
      if (price) {
        const percent = Math.round(((price - cost) / cost) * 100);
        this.profitMarginPercent.setValue(percent, { emitEvent: false });
      }
    });
  }

  protected onProductCostBlur(): void {
    this.recalculateCostPrice();
  }

  /** Sale price = (product cost + composition) × (1 + margin %). */
  protected onProfitMarginBlur(): void {
    const percent = this.profitMarginPercent.value;
    if (percent == null || this.formGroup().controls.baseCostPrice.value == null) {
      return;
    }

    const basePrice = roundCents(this.totalCost() * (1 + percent / 100));
    this.formGroup().controls.basePrice.setValue(basePrice);
    this.repriceKey.update(key => key + 1);
  }

  /** "Product cost" shows the saved cost as is (typed, or the purchases' average). */
  private seedPricing(): void {
    this.repriceKey.set(0);
    this.productCost.setValue(this.formGroup().controls.baseCostPrice.value, { emitEvent: false });
  }

  /** The product cost alone is saved; the composition is added only when pricing. */
  private recalculateCostPrice(): void {
    if (this.formGroup().controls.costFromPurchases.value) {
      return;
    }
    this.formGroup().controls.baseCostPrice.setValue(roundCents(this.productCost.value ?? 0));
  }
}
