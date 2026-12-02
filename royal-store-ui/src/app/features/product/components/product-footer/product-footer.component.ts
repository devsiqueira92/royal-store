import { Component, ElementRef, computed, inject, input } from '@angular/core';
import { FormArray, FormGroup } from '@angular/forms';
import {
  Product,
  ProductFormControls,
  ProductVariantFormControls,
} from '../../interfaces/product.interface';
import { ButtonComponent } from '@app/shared/components/button/button.component';
import {
  CreateProductRequest,
  CreateProductVariantRequest,
} from '../../interfaces/create-product-request.interface';
import {
  UpdateProductRequest,
  UpdateProductVariantRequest,
} from '../../interfaces/update-product-request.interface';
import {
  CreateServiceRequest,
  CreateServiceVariantRequest,
} from '../../interfaces/create-service-request.interface';
import {
  UpdateServiceRequest,
  UpdateServiceVariantRequest,
} from '../../interfaces/update-service-request.interface';
import { toProductPriceInputs } from '../../utils/product-price-form.util';
import { ProductFacade } from '../../facade/product.facade';
import { PriceListFacade } from '@app/features/price-list/facade/price-list.facade';
import { PriceList } from '@app/features/price-list/interfaces/price-list.interface';
import { ServiceFacade } from '../../facade/service.facade';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { map, startWith, switchMap, take } from 'rxjs';
import { DetailsSidebarService } from '@app/shared/services/details-sidebar.service';
import { CurrencyPipe } from '@angular/common';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { FormRevealService, focusFirstInvalid } from '@app/shared/services/form-reveal.service';
import { NotificationService } from '@app/shared/services/notification.service';

@Component({
  selector: 'app-product-footer',
  imports: [ButtonComponent, CurrencyPipe, TranslatePipe],
  templateUrl: './product-footer.component.html',
  styleUrl: './product-footer.component.scss',
})
export class ProductFooterComponent {
  itemType = input.required<number>();
  formGroup = input.required<FormGroup<ProductFormControls>>();
  variants = input.required<FormArray<FormGroup<ProductVariantFormControls>>>();
  /** An edited item is still loading (or a save is in flight): its form can't be sent yet. */
  loading = input<boolean>(false);

  private readonly productFacade = inject(ProductFacade);
  private readonly serviceFacade = inject(ServiceFacade);
  private readonly detailsSidebarService = inject(DetailsSidebarService);
  private readonly priceListFacade = inject(PriceListFacade);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly formReveal = inject(FormRevealService, { optional: true });
  private readonly notification = inject(NotificationService);
  private readonly translate = inject(TranslateService);

  constructor() {
    // The default list's id is needed to send the simple price field as its price.
    this.priceListFacade.loadPriceLists();
  }

  // Zoneless: FormArray mutations don't trigger change detection on their
  // own, so the summary is recomputed from the array's value stream.
  private readonly variantRows = toSignal(
    toObservable(this.variants).pipe(
      switchMap(variants =>
        variants.valueChanges.pipe(
          startWith(null),
          map(() => variants.controls.map(group => group.getRawValue())),
        ),
      ),
    ),
    { initialValue: [] },
  );

  private readonly priceLists = toSignal(this.priceListFacade.priceLists$, {
    initialValue: [] as PriceList[],
  });

  // The sale prices typed so far: the price table's rows, or the simple price field.
  private readonly priceRows = toSignal(
    toObservable(this.formGroup).pipe(
      switchMap(formGroup =>
        formGroup.valueChanges.pipe(
          startWith(null),
          map(() => {
            const rows = formGroup.controls.prices.controls.map(
              group => group.controls.salePrice.value,
            );
            return rows.length ? rows : [formGroup.controls.basePrice.value];
          }),
        ),
      ),
    ),
    { initialValue: [] as (number | null)[] },
  );

  protected readonly summary = computed(() => {
    const rows = this.variantRows();
    const totalUnits = rows.reduce(
      (total, row) => total + (Number(row.stockQuantity) || 0),
      0,
    );
    const prices = this.priceRows().filter(
      (price): price is number => price != null,
    );

    return {
      variantsCount: rows.length,
      totalUnits,
      minPrice: prices.length ? Math.min(...prices) : null,
      maxPrice: prices.length ? Math.max(...prices) : null,
    };
  });

  protected onClose(): void {
    this.productFacade.clearSelectedProduct();
    this.detailsSidebarService.closeDrawer();
  }

  protected onSubmit(event: Event): void {
    event.preventDefault();

    if (this.loading()) {
      return;
    }

    if (this.formGroup().invalid || this.variants().length === 0) {
      this.showErrors();
      return;
    }

    // The form's id decides create vs. update. The stored item is still needed on update for its
    // version, original variants and saved prices. The drawer closes once the save succeeds
    // (ProductFormComponent listens for it), so a failed save keeps what was typed.
    const id = this.formGroup().controls.id.value;

    this.productFacade.selectedProduct$
      .pipe(take(1))
      .subscribe(stored => {
        const product = id && stored?.id === id ? stored : null;
        if (id && !product) {
          return;
        }

        if (this.itemType() === 1) {
          this.submitService(product);
        } else {
          this.submitProduct(product);
        }
      });
  }

  /**
   * Save stays enabled: a disabled button can't say what is missing. A failed
   * attempt shows every error, opens the sections that hold them and moves focus
   * to the first one, so keyboard and screen-reader users land on it too.
   */
  private showErrors(): void {
    this.formGroup().markAllAsTouched();
    this.formReveal?.reveal();
    this.notification.warn({
      detail: this.translate.instant('product.form.invalidSubmit'),
    });

    // After the sections expand (PrimeNG panel animation) the field is focusable.
    const form = this.host.closest('form') ?? this.host;
    setTimeout(() => focusFirstInvalid(form), 350);
  }

  private submitProduct(product: Product | null): void {
    const raw = this.formGroup().getRawValue();

    const prices = toProductPriceInputs({
      rows: this.formGroup().controls.prices.controls,
      basePrice: raw.basePrice,
      defaultPriceListId:
        this.priceLists().find(list => list.isDefault)?.id ??
        product?.prices?.find(price => price.isDefault)?.priceListId ??
        null,
      saved: product?.prices ?? [],
    });

    const baseRequest = {
      categoryId: raw.categoryId ?? '',
      name: (raw.name ?? '').trim(),
      sku: (raw.sku ?? '').trim(),
      stockTrack: !!raw.stockTrack,
      baseCostPrice: raw.baseCostPrice ?? 0,
      description: raw.description?.trim() || undefined,
      unitOfMeasure: raw.unitOfMeasure!,
      ncm: raw.ncm?.trim() || undefined,
      cest: raw.cest?.trim() || undefined,
      origin: raw.origin ?? '0',
      measure: {
        netWeight: raw.netWeight ?? undefined,
        grossWeight: raw.grossWeight ?? undefined,
        width: raw.width ?? undefined,
        height: raw.height ?? undefined,
        length: raw.length ?? undefined,
      },
      taxProfileTemplateId: raw.taxProfileTemplateId ?? '',
      overrideTaxProfile: raw.overrideTaxProfile,
      defaultCfop: raw.defaultCfop?.trim() || undefined,
      icmsCst: raw.icmsCst?.trim() || undefined,
      pisCofinsCst: raw.pisCofinsCst?.trim() || undefined,
      ivaCst: raw.ivaCst?.trim() || undefined,
      isSelectiveTax: raw.isSelectiveTax,
      supplierId: raw.supplierId ?? undefined,
      prices,
      costCompositionId: raw.costCompositionId ?? null,
    };

    if (product) {
      const { variantsToAdd, variantsToUpdate } =
        this.buildProductVariantChanges(product);

      const request: UpdateProductRequest = {
        ...baseRequest,
        version: product.version,
        variantsToAdd,
        variantsToUpdate,
      };
      this.productFacade.saveProductEdit(product.id, request);
    } else {
      const variants = this.variants().controls.map(group =>
        this.toProductVariantRequest(group),
      );

      const request: CreateProductRequest = { ...baseRequest, variants };
      this.productFacade.createProduct(request);
    }
  }

  private submitService(product: Product | null): void {
    const raw = this.formGroup().getRawValue();

    const baseRequest = {
      categoryId: raw.categoryId ?? '',
      name: (raw.name ?? '').trim(),
      sku: (raw.sku ?? '').trim(),
      basePrice: raw.basePrice ?? 0,
      baseCostPrice: raw.baseCostPrice ?? 0,
      description: raw.description?.trim() || undefined,
      unitOfMeasure: raw.unitOfMeasure?.trim() || 'UN',
      nbs: raw.nbs?.trim() || '',
      issCode: raw.issCode?.trim() || '',
      taxProfileTemplateId: raw.taxProfileTemplateId ?? '',
      overrideTaxProfile: raw.overrideTaxProfile,
      pisCofinsCst: raw.pisCofinsCst?.trim() || undefined,
      ivaCst: raw.ivaCst?.trim() || undefined,
      isSelectiveTax: raw.isSelectiveTax,
      supplierId: raw.supplierId ?? undefined,
    };

    if (product) {
      const { variantsToAdd, variantsToUpdate } =
        this.buildServiceVariantChanges(product);

      const request: UpdateServiceRequest = {
        ...baseRequest,
        version: product.version,
        variantsToAdd,
        variantsToUpdate,
      };
      this.serviceFacade.saveServiceEdit(product.id, request);
    } else {
      const variants = this.variants().controls.map(group =>
        this.toServiceVariantRequest(group),
      );

      const request: CreateServiceRequest = { ...baseRequest, variants };
      this.serviceFacade.createService(request);
    }
  }

  private buildProductVariantChanges(product: Product): {
    variantsToAdd: CreateProductVariantRequest[];
    variantsToUpdate: UpdateProductVariantRequest[];
  } {
    const originalById = new Map(product.variants.map(v => [v.id, v]));

    const variantsToUpdate: UpdateProductVariantRequest[] = [];
    const variantsToAdd: CreateProductVariantRequest[] = [];

    for (const group of this.variants().controls) {
      const variantId = group.getRawValue().id;
      const original = variantId ? originalById.get(variantId) : undefined;
      const request = this.toProductVariantRequest(group);

      if (original) {
        variantsToUpdate.push({ variantId: original.id, ...request });
      } else {
        variantsToAdd.push(request);
      }
    }

    return { variantsToAdd, variantsToUpdate };
  }

  private buildServiceVariantChanges(product: Product): {
    variantsToAdd: CreateServiceVariantRequest[];
    variantsToUpdate: UpdateServiceVariantRequest[];
  } {
    const originalById = new Map(product.variants.map(v => [v.id, v]));

    const variantsToUpdate: UpdateServiceVariantRequest[] = [];
    const variantsToAdd: CreateServiceVariantRequest[] = [];

    for (const group of this.variants().controls) {
      const variantId = group.getRawValue().id;
      const original = variantId ? originalById.get(variantId) : undefined;
      const request = this.toServiceVariantRequest(group);

      if (original) {
        variantsToUpdate.push({ variantId: original.id, ...request });
      } else {
        variantsToAdd.push(request);
      }
    }

    return { variantsToAdd, variantsToUpdate };
  }

  private toProductVariantRequest(
    group: FormGroup<ProductVariantFormControls>,
  ): CreateProductVariantRequest {
    const variant = group.getRawValue();

    return {
      size: variant.size?.trim() || undefined,
      color: variant.color?.trim() || undefined,
      sku: variant.sku?.trim() || undefined,
      barcode: variant.barcode?.trim() || undefined,
      stockQuantity: variant.stockQuantity ?? undefined,
      minStockQuantity: variant.minStockQuantity ?? undefined,
    };
  }

  private toServiceVariantRequest(
    group: FormGroup<ProductVariantFormControls>,
  ): CreateServiceVariantRequest {
    const variant = group.getRawValue();

    return { optionName: (variant.optionName ?? '').trim() };
  }
}
