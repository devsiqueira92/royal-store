import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { TooltipModule } from 'primeng/tooltip';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { ConfirmationService } from 'primeng/api';
import { ProductListItem } from '../../interfaces/product-list-item.interface';
import { InfiniteScrollDirective } from '@app/shared/directives/infinite-scroll.directive';
import { SwitchComponent } from '@app/shared/components/switch/switch.component';
import { DetailsSidebarService } from '@app/shared/services/details-sidebar.service';
import { ProductFacade } from '../../facade/product.facade';
import { ProductFormComponent } from '../product-form/product-form.component';
import {
  getStockBreakdown,
  getStockDisplayStatus,
  StockDisplayStatus,
} from '../../utils/product-stock-status.util';

const DEFAULT_CATEGORY_COLOR = 'var(--p-surface-400)';

/** Icon per status: the tag never tells the status by color alone. */
const STATUS_ICON: Record<StockDisplayStatus, string> = {
  inStock: 'pi pi-check-circle',
  lowStock: 'pi pi-exclamation-triangle',
  partialStock: 'pi pi-minus-circle',
  outOfStock: 'pi pi-times-circle',
  untracked: 'pi pi-minus',
};

@Component({
  selector: 'app-products-table',
  imports: [
    TableModule,
    ButtonModule,
    TooltipModule,
    CurrencyPipe,
    DatePipe,
    TranslatePipe,
    SwitchComponent,
    InfiniteScrollDirective,
  ],
  templateUrl: './products-table.component.html',
  styleUrl: './products-table.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProductsTableComponent {
  private readonly productFacade = inject(ProductFacade);
  private readonly detailsSidebarService = inject(DetailsSidebarService);
  private readonly confirmationService = inject(ConfirmationService);
  private readonly translateService = inject(TranslateService);

  protected readonly products = toSignal(this.productFacade.products$, {
    initialValue: [] as ProductListItem[],
  });
  protected readonly loading = toSignal(this.productFacade.isLoadingProducts$, {
    initialValue: false,
  });
  protected readonly loadingMore = toSignal(this.productFacade.isLoadingMoreProducts$, {
    initialValue: false,
  });
  protected readonly hasMore = toSignal(this.productFacade.productsHasMore$, {
    initialValue: false,
  });
  protected readonly loadMoreFailed = toSignal(this.productFacade.productsLoadMoreFailed$, {
    initialValue: false,
  });
  protected readonly selectedProducts = toSignal(
    this.productFacade.selectedLabelProducts$,
    { initialValue: [] as ProductListItem[] },
  );

  /** The sentinel stays quiet while a page is loading, after a failure (retry button) and at the end. */
  protected readonly infiniteScrollDisabled = computed(
    () => !this.hasMore() || this.loading() || this.loadingMore() || this.loadMoreFailed(),
  );

  protected readonly defaultCategoryColor = DEFAULT_CATEGORY_COLOR;

  protected loadMore(): void {
    this.productFacade.loadMoreProducts();
  }

  protected onSelectionChange(products: ProductListItem[]): void {
    this.productFacade.setSelectedLabelProducts(products);
  }

  protected editProduct(product: ProductListItem): void {
    this.productFacade.loadProduct(product.id);
    this.detailsSidebarService.openDrawer(ProductFormComponent, {
      title: 'product.form.edit',
      subtitle: 'product.form.subtitle',
    });
  }

  protected updateStatus(product: ProductListItem): void {
    if (product.isActive) {
      this.productFacade.disableProduct(product.id);
    } else {
      this.productFacade.enableProduct(product.id);
    }
  }

  /** Asks first: the product is deleted for good. Sales already made keep what was sold. */
  protected confirmDelete(event: Event, product: ProductListItem): void {
    this.confirmationService.confirm({
      target: event.currentTarget as EventTarget,
      message: this.translateService.instant('product.delete.confirmation', {
        name: product.name,
      }),
      icon: 'pi pi-info-circle',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', outlined: true },
      acceptLabel: this.translateService.instant('product.delete.accept'),
      rejectLabel: this.translateService.instant('product.delete.reject'),
      accept: () => this.productFacade.deleteProduct(product.id),
    });
  }

  /** Null when the product doesn't control stock: its stored quantities mean nothing. */
  protected getTotalStock(product: ProductListItem): number | null {
    if (!product.stockTrack) {
      return null;
    }

    return product.variants.reduce(
      (total, variant) => total + (variant.stockQuantity ?? 0),
      0,
    );
  }

  /** A single variant shows the product SKU; several show how many there are. */
  protected getVariantSummary(product: ProductListItem): string {
    if (product.variants.length === 1) {
      return product.sku;
    }

    return product.variants.length > 0
      ? `${product.variants.length} variants`
      : '';
  }

  protected getStatus(product: ProductListItem): StockDisplayStatus {
    return getStockDisplayStatus(product);
  }

  protected getStatusIcon(status: StockDisplayStatus): string {
    return STATUS_ICON[status];
  }

  /**
   * Which variants explain the status, for products with several: "2 of 4 sold out" or
   * "1 of 3 below minimum". Null when there is nothing to add to the tag.
   */
  protected getStatusDetail(
    product: ProductListItem,
    status: StockDisplayStatus,
  ): { key: string; params: Record<string, number> } | null {
    if (product.variants.length < 2) {
      return null;
    }

    const { total, soldOut, low } = getStockBreakdown(product);
    if (status === 'partialStock') {
      return { key: 'product.status.detail.soldOut', params: { count: soldOut, total } };
    }
    if (status === 'lowStock') {
      return { key: 'product.status.detail.low', params: { count: low, total } };
    }
    return null;
  }
}
