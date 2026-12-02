import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { TranslatePipe } from '@ngx-translate/core';
import { ProductFacade } from '../../facade/product.facade';
import { DetailsSidebarService } from '@app/shared/services/details-sidebar.service';
import { ProductFormComponent } from '../../components/product-form/product-form.component';
import { ProductStatsComponent } from '../../components/product-stats/product-stats.component';
import { ProductFiltersComponent } from '../../components/product-filters/product-filters.component';
import { ProductsTableComponent } from '../../components/products-table/products-table.component';
import { UnitMeasureOptionFacade } from '@app/core/unit-measure-option/facade/unit-measure-option.facade';

@Component({
  imports: [
    RouterLink,
    ButtonModule,
    TranslatePipe,
    ProductStatsComponent,
    ProductFiltersComponent,
    ProductsTableComponent,
  ],
  templateUrl: './products.component.html',
  styleUrl: './products.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProductsComponent implements OnInit {
  private readonly productFacade = inject(ProductFacade);
  private readonly detailsSidebarService = inject(DetailsSidebarService);
  private readonly unitMeasureOptionFacade = inject(UnitMeasureOptionFacade);

  // The list is paged: counts come from the summary, not from the rows loaded so far.
  private readonly summary = toSignal(this.productFacade.summary$, {
    initialValue: null,
  });
  protected readonly selectedProducts = toSignal(
    this.productFacade.selectedLabelProducts$,
    { initialValue: [] },
  );

  protected readonly totalProducts = computed(
    () => this.summary()?.result ?? 0,
  );
  protected readonly categoriesCount = computed(
    () => this.summary()?.categoryCount ?? 0,
  );

  ngOnInit(): void {
    this.productFacade.loadProducts();
    this.productFacade.loadProductsSummary();
    this.unitMeasureOptionFacade.loadUnitMeasureOptions();
  }

  protected createProduct() {
    this.productFacade.clearSelectedProduct();
    this.detailsSidebarService.openDrawer(ProductFormComponent, {
      title: 'product.form.title',
      subtitle: 'product.form.subtitle',
    });
  }

  ngOnDestroy(): void {
    this.productFacade.clearSelectedProduct();
    this.detailsSidebarService.closeDrawer();
  }
}
