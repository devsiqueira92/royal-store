import { ChangeDetectionStrategy, Component, input, OnInit, output } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { Options } from '@app/shared/interceptors/options.interface';
import { InputFieldComponent } from '@app/shared/components/form-fields/input-field/input-field.component';
import { SelectFieldComponent } from '@app/shared/components/form-fields/select-field/select-field.component';
import { SizePickerFieldComponent } from '@app/shared/components/form-fields/size-picker-field/size-picker-field.component';
import { BarcodeInputFieldComponent } from '@app/shared/components/form-fields/barcode-input-field/barcode-input-field.component';
import { ProductPricingComponent } from '@app/features/product/components/product-pricing/product-pricing.component';
import { CreateProductRequest } from '@app/features/product/interfaces/create-product-request.interface';
import { createProductFormGroup, createVariantFormGroup } from '@app/features/product/utils/product-form.util';
import { generateSku } from '@app/features/product/utils/sku.util';
import { toProductPriceInputs } from '@app/features/product/utils/product-price-form.util';
import { QuickProductSeed } from '../../interfaces/purchase.interface';

/** Defaults of a product registered from a purchase; the full product form changes them later. */
const UNIT_OF_MEASURE = 'UN';
const ORIGIN = '0';

/**
 * Registers a product that is not in the catalog yet without leaving the purchase (074): name, category,
 * SKU, one size/color/barcode, and the product form's own pricing (cost, margin, price lists, cost
 * composition). Stock starts at zero: the purchase brings it in. Built on the product form's controls, so
 * the request matches what the product drawer sends. Created on each opening, seeded with what the search typed.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-purchase-quick-product',
  imports: [
    ReactiveFormsModule,
    TranslatePipe,
    ButtonModule,
    InputFieldComponent,
    SelectFieldComponent,
    SizePickerFieldComponent,
    BarcodeInputFieldComponent,
    ProductPricingComponent,
  ],
  templateUrl: './purchase-quick-product.component.html',
  styleUrl: './purchase-quick-product.component.scss',
})
export class PurchaseQuickProductComponent implements OnInit {
  readonly seed = input<QuickProductSeed | null>(null);
  readonly categories = input<Options[]>([]);
  readonly categoriesLoading = input(false);
  /** The store's default price list: the sale price typed goes there. */
  readonly defaultPriceListId = input<string | null>(null);
  readonly saving = input(false);

  readonly saved = output<CreateProductRequest>();
  readonly cancelled = output<void>();

  protected readonly form = createProductFormGroup();
  /** The one variant: stock tracked, starting at zero. */
  protected readonly variant = createVariantFormGroup({ stockQuantity: 0, minStockQuantity: 0 });

  ngOnInit(): void {
    this.form.controls.variants.push(this.variant);
    this.form.patchValue({ unitOfMeasure: UNIT_OF_MEASURE, origin: ORIGIN, stockTrack: true });

    const seed = this.seed();
    if (seed) {
      this.form.controls.name.setValue(seed.name || null);
      this.variant.controls.barcode.setValue(seed.barcode);
    }
  }

  /** Same code as the product form: the category's first letters and a random suffix. */
  protected generateSku(): void {
    const categoryId = this.form.controls.categoryId.value;
    const category = this.categories().find(option => option.code === categoryId);
    const sku = this.form.controls.sku;
    sku.setValue(generateSku(category?.description));
    sku.markAsDirty();
  }

  protected onSubmit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const raw = this.form.getRawValue();
    const variant = this.variant.getRawValue();
    const sku = (raw.sku ?? '').trim();

    this.saved.emit({
      categoryId: raw.categoryId!,
      name: (raw.name ?? '').trim(),
      sku,
      stockTrack: true,
      baseCostPrice: raw.baseCostPrice ?? 0,
      unitOfMeasure: raw.unitOfMeasure ?? UNIT_OF_MEASURE,
      origin: raw.origin ?? ORIGIN,
      taxProfileTemplateId: null,
      overrideTaxProfile: false,
      costCompositionId: raw.costCompositionId ?? null,
      prices: toProductPriceInputs({
        rows: this.form.controls.prices.controls,
        basePrice: raw.basePrice,
        defaultPriceListId: this.defaultPriceListId(),
        saved: [],
      }),
      variants: [
        {
          size: variant.size ?? undefined,
          color: variant.color?.trim() || undefined,
          // Same rule as the product form: the item's SKU plus the variant's position.
          sku: `${sku}-1`,
          barcode: variant.barcode?.trim() || undefined,
          stockQuantity: 0,
          minStockQuantity: 0,
        },
      ],
    });
  }
}
