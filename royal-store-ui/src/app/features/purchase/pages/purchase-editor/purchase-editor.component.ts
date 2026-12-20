import { ChangeDetectionStrategy, Component, computed, inject, OnDestroy, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { ConfirmationService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { TagModule } from 'primeng/tag';
import { filter, map, merge, startWith } from 'rxjs';
import { Options } from '@app/shared/interceptors/options.interface';
import { formatDateOnly, parseDateOnly } from '@app/shared/utils/date-only.util';
import { NotificationService } from '@app/shared/services/notification.service';
import { PlainDatePipe } from '@app/shared/pipes/plain-date.pipe';
import { DetailLayoutComponent } from '@app/shared/components/layouts/detail-layout/detail-layout.component';
import { SelectFieldComponent } from '@app/shared/components/form-fields/select-field/select-field.component';
import { DatepickerFieldComponent } from '@app/shared/components/form-fields/datepicker-field/datepicker-field.component';
import { InputFieldComponent } from '@app/shared/components/form-fields/input-field/input-field.component';
import { InputNumberFieldComponent } from '@app/shared/components/form-fields/input-number-field/input-number-field.component';
import { TextareaFieldComponent } from '@app/shared/components/form-fields/textarea-field/textarea-field.component';
import { SupplierFacade } from '@app/features/supplier/facade/supplier.facade';
import { Supplier } from '@app/features/supplier/interfaces/supplier.interface';
import { CategoryFacade } from '@app/features/category/facade/category.facade';
import { Category } from '@app/features/category/interfaces/category.interface';
import { PriceListFacade } from '@app/features/price-list/facade/price-list.facade';
import { PriceList } from '@app/features/price-list/interfaces/price-list.interface';
import { CreateProductRequest } from '@app/features/product/interfaces/create-product-request.interface';
import { PurchaseFacade } from '../../facade/purchase.facade';
import {
  PurchasableVariant,
  Purchase,
  PURCHASE_LIMITS,
  PurchaseFormControls,
  PurchaseItemFormControls,
  PurchaseRequest,
  QuickProductSeed,
} from '../../interfaces/purchase.interface';
import { PurchaseItemsComponent } from '../../components/purchase-items/purchase-items.component';
import { PurchaseItemsViewComponent } from '../../components/purchase-items-view/purchase-items-view.component';
import { PurchaseTotalsComponent } from '../../components/purchase-totals/purchase-totals.component';
import { PurchaseVariantSearchComponent } from '../../components/purchase-variant-search/purchase-variant-search.component';
import { PurchaseQuickProductComponent } from '../../components/purchase-quick-product/purchase-quick-product.component';
import { PURCHASE_STATUS_SEVERITY } from '../../components/purchase-table/purchase-table.component';
import { purchaseTotals, PurchaseTotals, roundMoney } from '../../utils/purchase-totals.util';

const NEW_ID = 'new';

/** A search made only of 8 to 14 digits is a barcode (EAN/GTIN), not a name. */
const BARCODE_PATTERN = /^\d{8,14}$/;

/**
 * A purchase (074 US1/US2). New and draft purchases are edited here and can be received; a received purchase
 * is shown with the freight and discount each line absorbed, and can be cancelled (stock reversed). The smart
 * component: it owns the form and talks to the store; the pieces below are presentational.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DatePipe,
    PlainDatePipe,
    ReactiveFormsModule,
    TranslatePipe,
    ButtonModule,
    DialogModule,
    TagModule,
    DetailLayoutComponent,
    SelectFieldComponent,
    DatepickerFieldComponent,
    InputFieldComponent,
    InputNumberFieldComponent,
    TextareaFieldComponent,
    PurchaseItemsComponent,
    PurchaseItemsViewComponent,
    PurchaseTotalsComponent,
    PurchaseVariantSearchComponent,
    PurchaseQuickProductComponent,
  ],
  templateUrl: './purchase-editor.component.html',
  styleUrl: './purchase-editor.component.scss',
})
export class PurchaseEditorComponent implements OnDestroy {
  private readonly facade = inject(PurchaseFacade);
  private readonly supplierFacade = inject(SupplierFacade);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly confirmation = inject(ConfirmationService);
  private readonly translate = inject(TranslateService);
  private readonly notification = inject(NotificationService);
  private readonly categoryFacade = inject(CategoryFacade);
  private readonly priceListFacade = inject(PriceListFacade);

  private readonly routeId = this.route.snapshot.paramMap.get('id') ?? NEW_ID;
  protected readonly isNew = this.routeId === NEW_ID;

  protected readonly form = this.buildForm();
  protected readonly limits = PURCHASE_LIMITS;
  protected readonly severity = PURCHASE_STATUS_SEVERITY;

  protected readonly purchase = toSignal(
    this.facade.selected$.pipe(map(selected => (selected?.id === this.routeId ? selected : null))),
    { initialValue: null as Purchase | null },
  );
  protected readonly isLoading = toSignal(this.facade.isLoadingSelected$, { initialValue: false });
  protected readonly isSaving = toSignal(this.facade.isSaving$, { initialValue: false });
  protected readonly variantResults = toSignal(this.facade.variantResults$, {
    initialValue: [] as PurchasableVariant[],
  });
  protected readonly isSearchingVariants = toSignal(this.facade.isSearchingVariants$, { initialValue: false });

  // ── Quick product registration ──────────────────────────────────────────────────────────────

  /** What the search last asked for: it seeds the registration when nothing was found. */
  private readonly lastSearch = signal('');
  /** Null while the dialog is closed. */
  protected readonly quickProductSeed = signal<QuickProductSeed | null>(null);
  protected readonly isCreatingProduct = toSignal(this.facade.isCreatingProduct$, { initialValue: false });

  private readonly categories = toSignal(this.categoryFacade.categories$, { initialValue: [] as Category[] });
  protected readonly categoriesLoading = toSignal(this.categoryFacade.isLoading$, { initialValue: false });
  protected readonly categoryOptions = computed<Options[]>(() =>
    this.categories()
      .filter(category => category.isActive)
      .map(category => ({ code: category.id, description: category.name })),
  );
  private readonly priceLists = toSignal(this.priceListFacade.priceLists$, { initialValue: [] as PriceList[] });
  protected readonly defaultPriceListId = computed(
    () => this.priceLists().find(list => list.isDefault && list.isActive)?.id ?? null,
  );

  /** New purchases and drafts are edited; anything else is only shown. */
  protected readonly editable = computed(() => this.isNew || this.purchase()?.status === 'draft');

  private readonly suppliers = toSignal(this.supplierFacade.suppliers$, { initialValue: [] as Supplier[] });
  private readonly selectedSupplierId = toSignal(
    this.form.controls.supplierId.valueChanges.pipe(startWith(this.form.controls.supplierId.value)),
    { initialValue: null as string | null },
  );

  /** Inactive suppliers cannot be chosen, but a draft that already has one keeps it (074 edge cases). */
  protected readonly supplierOptions = computed<Options[]>(() =>
    this.suppliers()
      .filter(supplier => supplier.isActive || supplier.id === this.selectedSupplierId())
      .map(supplier => ({ code: supplier.id, description: supplier.name })),
  );

  private readonly formValue = toSignal(
    merge(this.form.valueChanges, this.form.controls.items.valueChanges).pipe(
      startWith(null),
      map(() => this.form.getRawValue()),
    ),
    { initialValue: this.form.getRawValue() },
  );

  protected readonly totals = computed<PurchaseTotals>(() => {
    const purchase = this.purchase();
    if (!this.editable() && purchase) {
      return {
        subtotal: purchase.subtotal,
        freight: purchase.freight,
        discount: purchase.discount,
        total: purchase.total,
      };
    }
    const value = this.formValue();
    return purchaseTotals(value.items, value.freight, value.discount);
  });

  protected readonly itemCount = computed(() =>
    this.editable() ? this.formValue().items.length : (this.purchase()?.items.length ?? 0),
  );

  constructor() {
    if (this.isNew) {
      this.facade.clearSelected();
    } else {
      this.facade.loadPurchase(this.routeId);
    }

    // Filled once per loaded draft: later emissions (a save) must not overwrite what is being typed.
    let filled = false;
    this.facade.selected$
      .pipe(
        filter((purchase): purchase is Purchase => purchase?.id === this.routeId),
        takeUntilDestroyed(),
      )
      .subscribe(purchase => {
        if (purchase.status === 'draft' && !filled) {
          this.fillFrom(purchase);
        }
        filled = true;
      });

    // A new draft gets its own address, so a reload or a shared link opens it again.
    this.facade.saved$.pipe(takeUntilDestroyed()).subscribe(purchase => {
      this.notification.success({ summary: this.translate.instant('purchase.editor.saved') });
      if (this.isNew) {
        this.router.navigate(['/purchases', purchase.id], { replaceUrl: true });
      } else {
        this.form.markAsPristine();
      }
    });

    this.facade.received$.pipe(takeUntilDestroyed()).subscribe(purchase => {
      this.notification.success({ summary: this.translate.instant('purchase.editor.receivedToast') });
      if (this.isNew) {
        this.router.navigate(['/purchases', purchase.id], { replaceUrl: true });
      }
    });

    this.facade.cancelled$
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.notification.success({ summary: this.translate.instant('purchase.editor.cancelledToast') }));

    // The new product goes straight onto the purchase, at the cost typed for it.
    this.facade.productCreated$.pipe(takeUntilDestroyed()).subscribe(variant => {
      this.quickProductSeed.set(null);
      this.notification.success({
        summary: this.translate.instant('purchase.quickProduct.created', { name: variant.productName }),
      });
      this.onPickVariant(variant);
    });

    this.facade.deleted$.pipe(takeUntilDestroyed()).subscribe(() => {
      this.notification.success({ summary: this.translate.instant('purchase.editor.deletedToast') });
      this.router.navigate(['/purchases']);
    });
  }

  ngOnDestroy(): void {
    this.facade.clearSelected();
  }

  protected get items(): FormArray<FormGroup<PurchaseItemFormControls>> {
    return this.form.controls.items;
  }

  protected onSearchVariants(term: string): void {
    this.lastSearch.set(term.trim());
    this.facade.searchVariants(term);
  }

  protected openQuickProduct(): void {
    this.categoryFacade.loadCategories();
    this.priceListFacade.loadPriceLists();
    const term = this.lastSearch();
    this.quickProductSeed.set(
      BARCODE_PATTERN.test(term) ? { name: '', barcode: term } : { name: term, barcode: null },
    );
  }

  protected closeQuickProduct(): void {
    if (!this.isCreatingProduct()) {
      this.quickProductSeed.set(null);
    }
  }

  /**
   * The modal sends the product as the product form would; the purchase adds its supplier. The line takes
   * the product cost (the composition is never part of it).
   */
  protected onQuickProductSaved(request: CreateProductRequest): void {
    if (!this.defaultPriceListId()) {
      this.notification.warn({ summary: this.translate.instant('purchase.quickProduct.noDefaultPriceList') });
      return;
    }
    const supplierId = this.form.controls.supplierId.value;
    const supplierActive = this.suppliers().some(supplier => supplier.id === supplierId && supplier.isActive);
    this.facade.quickCreateProduct({ ...request, supplierId: supplierActive && supplierId ? supplierId : undefined });
  }

  /** A variant already on the purchase is not added twice: its line gets one more unit instead. */
  protected onPickVariant(variant: PurchasableVariant): void {
    const existing = this.items.controls.find(group => group.controls.variantId.value === variant.variantId);
    if (existing) {
      const quantity = existing.controls.quantity;
      quantity.setValue((quantity.value ?? 0) + 1);
      return;
    }
    if (this.items.length >= PURCHASE_LIMITS.maxItems) {
      this.notification.warn({
        summary: this.translate.instant('purchase.editor.tooManyItems', { max: PURCHASE_LIMITS.maxItems }),
      });
      return;
    }
    this.items.push(
      this.buildItem({
        variantId: variant.variantId,
        productName: variant.productName,
        variantLabel: variant.variantLabel,
        sku: variant.sku,
        quantity: 1,
        // The average cost carries four places; a typed unit cost has two.
        unitCost: roundMoney(variant.currentCost),
      }),
    );
    this.form.markAsDirty();
  }

  protected onRemoveItem(index: number): void {
    this.items.removeAt(index);
    this.form.markAsDirty();
  }

  protected onSave(): void {
    this.submit(false);
  }

  protected onSaveAndReceive(event: Event): void {
    if (!this.validate()) {
      return;
    }
    if (this.items.length === 0) {
      this.notification.warn({ summary: this.translate.instant('purchase.editor.receiveNeedsItems') });
      return;
    }
    if (this.totals().total < 0) {
      this.notification.warn({ summary: this.translate.instant('purchase.editor.discountTooHigh') });
      return;
    }
    this.confirm(event, 'purchase.editor.receiveConfirm', 'purchase.editor.receiveAccept', 'primary', () =>
      this.submit(true),
    );
  }

  protected onCancelPurchase(event: Event): void {
    const purchase = this.purchase();
    if (!purchase) {
      return;
    }
    this.confirm(event, 'purchase.editor.cancelConfirm', 'purchase.editor.cancelAccept', 'danger', () =>
      this.facade.cancel(purchase.id, purchase.version),
    );
  }

  protected onDelete(event: Event): void {
    const purchase = this.purchase();
    if (!purchase) {
      return;
    }
    this.confirm(event, 'purchase.editor.deleteConfirm', 'purchase.editor.deleteAccept', 'danger', () =>
      this.facade.delete(purchase.id),
    );
  }

  private submit(receive: boolean): void {
    if (!this.validate()) {
      return;
    }
    const request = this.toRequest();
    const purchase = this.purchase();
    if (purchase) {
      this.facade.update({ ...request, id: purchase.id, version: purchase.version }, receive);
    } else {
      this.facade.create(request, receive);
    }
  }

  private validate(): boolean {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.notification.warn({ summary: this.translate.instant('purchase.editor.invalid') });
      return false;
    }
    return true;
  }

  private confirm(
    event: Event,
    messageKey: string,
    acceptKey: string,
    severity: 'primary' | 'danger',
    accept: () => void,
  ): void {
    this.confirmation.confirm({
      target: event.currentTarget as EventTarget,
      message: this.translate.instant(messageKey),
      icon: 'pi pi-info-circle',
      acceptButtonProps: { severity },
      rejectButtonProps: { severity: 'secondary', outlined: true },
      acceptLabel: this.translate.instant(acceptKey),
      rejectLabel: this.translate.instant('purchase.editor.keep'),
      accept,
    });
  }

  private toRequest(): PurchaseRequest {
    const value = this.form.getRawValue();
    return {
      supplierId: value.supplierId,
      purchaseDate: formatDateOnly(value.purchaseDate ?? new Date()) ?? '',
      invoiceNumber: value.invoiceNumber?.trim() || null,
      freight: value.freight ?? 0,
      discount: value.discount ?? 0,
      notes: value.notes?.trim() || null,
      items: value.items.map(item => ({
        variantId: item.variantId,
        quantity: item.quantity ?? 0,
        unitCost: item.unitCost ?? 0,
      })),
    };
  }

  private fillFrom(purchase: Purchase): void {
    this.items.clear({ emitEvent: false });
    for (const item of purchase.items) {
      this.items.push(
        this.buildItem({
          variantId: item.variantId,
          productName: item.productName,
          variantLabel: item.variantLabel,
          sku: item.sku,
          quantity: item.quantity,
          unitCost: item.unitCost,
        }),
        { emitEvent: false },
      );
    }
    // One emission once every line is in: the items table and the totals follow it.
    this.items.updateValueAndValidity();
    this.form.patchValue({
      supplierId: purchase.supplierId,
      purchaseDate: parseDateOnly(purchase.purchaseDate),
      invoiceNumber: purchase.invoiceNumber,
      freight: purchase.freight,
      discount: purchase.discount,
      notes: purchase.notes,
    });
    this.form.markAsPristine();
  }

  private buildItem(value: {
    variantId: string;
    productName: string;
    variantLabel: string;
    sku: string;
    quantity: number;
    unitCost: number;
  }): FormGroup<PurchaseItemFormControls> {
    return new FormGroup<PurchaseItemFormControls>({
      variantId: new FormControl(value.variantId, { nonNullable: true }),
      productName: new FormControl(value.productName, { nonNullable: true }),
      variantLabel: new FormControl(value.variantLabel, { nonNullable: true }),
      sku: new FormControl(value.sku, { nonNullable: true }),
      quantity: new FormControl<number | null>(value.quantity, [Validators.required, Validators.min(0.001)]),
      unitCost: new FormControl<number | null>(value.unitCost, [Validators.required, Validators.min(0)]),
    });
  }

  private buildForm(): FormGroup<PurchaseFormControls> {
    return new FormGroup<PurchaseFormControls>({
      supplierId: new FormControl<string | null>(null),
      purchaseDate: new FormControl<Date | null>(new Date(), [Validators.required]),
      invoiceNumber: new FormControl<string | null>(null, [
        Validators.maxLength(PURCHASE_LIMITS.invoiceNumberMaxLength),
      ]),
      freight: new FormControl<number | null>(0, [Validators.min(0)]),
      discount: new FormControl<number | null>(0, [Validators.min(0)]),
      notes: new FormControl<string | null>(null, [Validators.maxLength(PURCHASE_LIMITS.notesMaxLength)]),
      items: new FormArray<FormGroup<PurchaseItemFormControls>>([]),
    });
  }
}
