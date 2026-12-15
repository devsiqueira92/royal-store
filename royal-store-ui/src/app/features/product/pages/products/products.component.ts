import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { TranslatePipe } from '@ngx-translate/core';
import { ProductFacade } from '../../facade/product.facade';
import { DetailsSidebarService } from '@app/shared/services/details-sidebar.service';
import { ProductFormComponent } from '../../components/product-form/product-form.component';
import { ProductStatsComponent } from '../../components/product-stats/product-stats.component';
import { ProductFiltersComponent } from '../../components/product-filters/product-filters.component';
import { ProductsTableComponent } from '../../components/products-table/products-table.component';
import { UnitMeasureOptionFacade } from '@app/core/unit-measure-option/facade/unit-measure-option.facade';
import { PRODUCT_FILTER_PARAM, STAGNANT_FILTER } from '../../utils/product-link.util';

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
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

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
    this.applyLinkedFilter();
    this.productFacade.loadProducts(this.productFacade.listParams());
    this.productFacade.loadProductsSummary();
    this.unitMeasureOptionFacade.loadUnitMeasureOptions();
  }

  /**
   * `?filter=stagnant` (dashboard link) turns the stagnant card on, then leaves the URL: the cards own the
   * filter from here, so a reload does not bring back one the user has since turned off.
   */
  private applyLinkedFilter(): void {
    const filter = this.route.snapshot.queryParamMap.get(PRODUCT_FILTER_PARAM);
    if (filter !== STAGNANT_FILTER) {
      return;
    }

    this.productFacade.setStagnantFilter(true);
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { [PRODUCT_FILTER_PARAM]: null },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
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
