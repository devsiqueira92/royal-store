import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { InfiniteScrollDirective } from '@app/shared/directives/infinite-scroll.directive';
import { PlainDatePipe } from '@app/shared/pipes/plain-date.pipe';
import { PurchaseListItem, PurchaseStatus } from '../../interfaces/purchase.interface';

export type PurchaseStatusSeverity = 'secondary' | 'success' | 'danger';

export const PURCHASE_STATUS_SEVERITY: Record<PurchaseStatus, PurchaseStatusSeverity> = {
  draft: 'secondary',
  received: 'success',
  cancelled: 'danger',
};

/** The purchases, newest first, scrolled in pages. Presentational: reports the row opened and the next page asked for. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-purchase-table',
  imports: [CurrencyPipe, TranslatePipe, ButtonModule, TableModule, TagModule, InfiniteScrollDirective, PlainDatePipe],
  templateUrl: './purchase-table.component.html',
  styleUrl: './purchase-table.component.scss',
})
export class PurchaseTableComponent {
  readonly purchases = input.required<PurchaseListItem[]>();
  readonly loading = input(false);
  readonly loadingMore = input(false);
  readonly hasMore = input(false);
  readonly loadMoreFailed = input(false);

  readonly open = output<PurchaseListItem>();
  readonly loadMore = output<void>();

  protected severityOf(status: PurchaseStatus): PurchaseStatusSeverity {
    return PURCHASE_STATUS_SEVERITY[status];
  }

  /** The sentinel stays quiet while a page loads, after a failure (retry button) and at the end. */
  protected readonly infiniteScrollDisabled = computed(
    () => !this.hasMore() || this.loading() || this.loadingMore() || this.loadMoreFailed(),
  );
}
