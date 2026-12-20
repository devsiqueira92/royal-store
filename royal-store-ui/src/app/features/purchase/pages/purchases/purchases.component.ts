import { ChangeDetectionStrategy, Component, computed, inject, OnInit, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { Options } from '@app/shared/interceptors/options.interface';
import { formatDateOnly } from '@app/shared/utils/date-only.util';
import { SupplierFacade } from '@app/features/supplier/facade/supplier.facade';
import { Supplier } from '@app/features/supplier/interfaces/supplier.interface';
import { PurchaseFacade } from '../../facade/purchase.facade';
import {
  PurchaseListItem,
  PurchaseStatusChip,
  PurchaseStatusFilter,
} from '../../interfaces/purchase.interface';
import { PurchaseFiltersComponent } from '../../components/purchase-filters/purchase-filters.component';
import { PurchaseTableComponent } from '../../components/purchase-table/purchase-table.component';

const STATUS_CHIPS: PurchaseStatusChip[] = [
  { value: 'all', labelKey: 'purchase.filters.all' },
  { value: 'draft', labelKey: 'purchase.status.draft' },
  { value: 'received', labelKey: 'purchase.status.received' },
  { value: 'cancelled', labelKey: 'purchase.status.cancelled' },
];

/**
 * Purchases of goods (074): drafts, received and cancelled. The smart component of the list: it owns the
 * filters and hands plain data down; filtering and paging happen on the API.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TranslatePipe, ButtonModule, PurchaseFiltersComponent, PurchaseTableComponent],
  templateUrl: './purchases.component.html',
  styleUrl: './purchases.component.scss',
})
export class PurchasesComponent implements OnInit {
  private readonly facade = inject(PurchaseFacade);
  private readonly supplierFacade = inject(SupplierFacade);
  private readonly router = inject(Router);

  protected readonly purchases = toSignal(this.facade.purchases$, { initialValue: [] as PurchaseListItem[] });
  protected readonly isLoading = toSignal(this.facade.isLoadingPurchases$, { initialValue: false });
  protected readonly isLoadingMore = toSignal(this.facade.isLoadingMorePurchases$, { initialValue: false });
  protected readonly hasMore = toSignal(this.facade.purchasesHasMore$, { initialValue: false });
  protected readonly loadMoreFailed = toSignal(this.facade.purchasesLoadMoreFailed$, { initialValue: false });

  private readonly suppliers = toSignal(this.supplierFacade.suppliers$, { initialValue: [] as Supplier[] });

  /** Inactive suppliers stay: their old purchases are still filtered by them. */
  protected readonly supplierOptions = computed<Options[]>(() =>
    this.suppliers().map(supplier => ({ code: supplier.id, description: supplier.name })),
  );

  protected readonly chips = STATUS_CHIPS;
  protected readonly status = signal<PurchaseStatusFilter>('all');
  protected readonly supplierId = signal<string | null>(null);
  protected readonly from = signal<Date | null>(null);
  protected readonly to = signal<Date | null>(null);

  ngOnInit(): void {
    this.load();
  }

  protected onStatusChange(status: PurchaseStatusFilter): void {
    this.status.set(status);
    this.load();
  }

  protected onSupplierChange(supplierId: string | null): void {
    this.supplierId.set(supplierId);
    this.load();
  }

  protected onFromChange(from: Date | null): void {
    this.from.set(from);
    this.load();
  }

  protected onToChange(to: Date | null): void {
    this.to.set(to);
    this.load();
  }

  protected onLoadMore(): void {
    this.facade.loadMorePurchases();
  }

  protected onOpen(purchase: PurchaseListItem): void {
    this.router.navigate(['/purchases', purchase.id]);
  }

  protected onCreate(): void {
    this.router.navigate(['/purchases', 'new']);
  }

  private load(): void {
    const status = this.status();
    this.facade.loadPurchases({
      status: status === 'all' ? null : status,
      supplierId: this.supplierId(),
      from: formatDateOnly(this.from()),
      to: formatDateOnly(this.to()),
    });
  }
}
