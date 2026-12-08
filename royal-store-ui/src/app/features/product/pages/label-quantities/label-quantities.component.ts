import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { PriceListFacade } from '@app/features/price-list/facade/price-list.facade';
import { PriceList } from '@app/features/price-list/interfaces/price-list.interface';
import {
  LabelQuantitiesTableComponent,
  LabelQuantityChange,
  LabelQuantityRow,
} from '../../components/label-quantities-table/label-quantities-table.component';
import { ProductFacade } from '../../facade/product.facade';
import { Product } from '../../interfaces/product.interface';
import {
  buildLabelPrintLines,
  filterLabelPrintLines,
  LabelQuantities,
  labelQuantityFor,
} from '../../utils/label-print.util';

/**
 * Step between the products list and the print screen: how many labels each picked
 * product (or variant) gets. Amounts live in the store, so the print screen and a
 * trip back here both see them.
 */
@Component({
  imports: [
    FormsModule,
    TranslatePipe,
    RouterLink,
    ButtonModule,
    ToggleSwitchModule,
    LabelQuantitiesTableComponent,
  ],
  templateUrl: './label-quantities.component.html',
  styleUrl: './label-quantities.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LabelQuantitiesComponent {
  private readonly productFacade = inject(ProductFacade);
  private readonly priceListFacade = inject(PriceListFacade);

  private readonly products = toSignal(this.productFacade.labelProducts$, {
    initialValue: [] as Product[],
  });

  private readonly priceLists = toSignal(this.priceListFacade.priceLists$, {
    initialValue: [] as PriceList[],
  });

  private readonly quantities = toSignal(this.productFacade.labelQuantities$, {
    initialValue: {} as LabelQuantities,
  });

  protected readonly isLoading = toSignal(this.productFacade.isLoadingLabelProducts$, {
    initialValue: false,
  });

  protected readonly onlyInStock = toSignal(this.productFacade.labelOnlyInStock$, {
    initialValue: false,
  });

  private readonly lines = computed(() => buildLabelPrintLines(this.products(), this.priceLists()));

  /** Lines hidden by the stock switch; they print nothing while it is on. */
  protected readonly hiddenCount = computed(() =>
    this.onlyInStock() ? this.lines().filter((line) => !line.inStock).length : 0,
  );

  protected readonly rows = computed<LabelQuantityRow[]>(() => {
    const quantities = this.quantities();
    return filterLabelPrintLines(this.lines(), this.onlyInStock()).map((line) => ({
      key: line.key,
      name: line.product.name,
      sku: line.product.sku,
      quantity: labelQuantityFor(line, quantities),
      defaultQuantity: line.defaultQuantity,
    }));
  });

  protected readonly totalLabels = computed(() =>
    this.rows().reduce((sum, row) => sum + row.quantity, 0),
  );

  protected readonly hasChanges = computed(() =>
    this.rows().some((row) => row.quantity !== row.defaultQuantity),
  );

  constructor() {
    this.productFacade.loadLabelProducts();
    this.priceListFacade.loadPriceLists();
  }

  protected onQuantityChanged({ key, quantity }: LabelQuantityChange): void {
    this.productFacade.setLabelQuantity(key, quantity);
  }

  protected onOnlyInStockChange(onlyInStock: boolean): void {
    this.productFacade.setLabelOnlyInStock(onlyInStock);
  }

  protected resetQuantities(): void {
    this.productFacade.resetLabelQuantities();
  }
}
