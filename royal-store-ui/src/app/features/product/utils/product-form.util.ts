import { FormArray, FormControl, FormGroup, Validators } from '@angular/forms';
import { ProductPriceFormControls } from '../interfaces/price-list.interface';
import { ProductFormControls, ProductVariant, ProductVariantFormControls } from '../interfaces/product.interface';

/** Values to start a variant row from (an existing variant, a copy, or nothing). */
export type VariantSeed = Partial<{
  [K in keyof ProductVariant]: ProductVariant[K] | null;
}>;

/**
 * The product form's controls and rules, shared by the product drawer and the purchase screen's quick
 * registration (074), so both send what the API expects.
 */
export function createProductFormGroup(): FormGroup<ProductFormControls> {
  return new FormGroup<ProductFormControls>({
    id: new FormControl(null),
    type: new FormControl(0, { nonNullable: true }),
    categoryId: new FormControl(null, [Validators.required]),
    name: new FormControl(null, [
      Validators.required,
      Validators.maxLength(120),
    ]),
    sku: new FormControl(null, [
      Validators.required,
      Validators.maxLength(50),
    ]),
    description: new FormControl(null, [Validators.maxLength(500)]),
    basePrice: new FormControl(0, [
      Validators.required,
      Validators.min(0.01),
    ]),
    baseCostPrice: new FormControl(0, [Validators.min(0.01)]),
    unitOfMeasure: new FormControl(null),
    isActive: new FormControl(true),
    supplierId: new FormControl(null),

    stockTrack: new FormControl(true),
    taxProfileTemplateId: new FormControl(null),
    ncm: new FormControl(null, [Validators.maxLength(10)]),
    origin: new FormControl('0', [Validators.required]),
    nbs: new FormControl({ value: null, disabled: true }),
    issCode: new FormControl({ value: null, disabled: true }),

    overrideTaxProfile: new FormControl(false, { nonNullable: true }),
    cest: new FormControl(null),
    defaultCfop: new FormControl({ value: null, disabled: true }),
    icmsCst: new FormControl({ value: null, disabled: true }),
    pisCofinsCst: new FormControl({ value: null, disabled: true }),
    isSelectiveTax: new FormControl(
      { value: false, disabled: true },
      { nonNullable: true },
    ),

    netWeight: new FormControl(null, [Validators.min(0)]),
    grossWeight: new FormControl(null, [Validators.min(0)]),
    width: new FormControl(null, [Validators.min(0)]),
    height: new FormControl(null, [Validators.min(0)]),
    length: new FormControl(null, [Validators.min(0)]),

    variants: new FormArray<FormGroup<ProductVariantFormControls>>([]),
    prices: new FormArray<FormGroup<ProductPriceFormControls>>([]),
    costCompositionId: new FormControl<string | null>(null),
    costFromPurchases: new FormControl(false, { nonNullable: true }),
  });
}

/** One variant row: size defaults to one-size; SKU and stock rules follow the product (see product-variants). */
export function createVariantFormGroup(source?: VariantSeed): FormGroup<ProductVariantFormControls> {
  return new FormGroup<ProductVariantFormControls>({
    id: new FormControl(source?.id ?? null),
    size: new FormControl(source?.size ?? 'osfa', [Validators.required]),
    color: new FormControl(source?.color ?? null, [Validators.maxLength(50)]),
    optionName: new FormControl(source?.optionName ?? null),
    sku: new FormControl(source?.sku ?? null, [Validators.maxLength(50)]),
    barcode: new FormControl(source?.barcode ?? null, [
      Validators.maxLength(14),
    ]),
    stockQuantity: new FormControl(source?.stockQuantity ?? null, [
      Validators.min(0),
    ]),
    minStockQuantity: new FormControl(source?.minStockQuantity ?? 0, [
      Validators.min(0),
    ]),
  });
}
