import { ChangeDetectionStrategy, Component, computed, inject, OnDestroy, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { ConfirmationService } from 'primeng/api';
import { debounceTime, distinctUntilChanged, Subject } from 'rxjs';
import { DetailsSidebarService } from '@app/shared/services/details-sidebar.service';
import { ReceivableFacade } from '../../facade/receivable.facade';
import {
  Receivable,
  ReceivableFilter,
  ReceivableFilterChip,
  ReceivableSummary,
} from '../../interfaces/receivable.interface';
import { DEFAULT_RECEIVABLE_PAGE_SIZE } from '../../store/receivable.reducer';
import { ReceivableFiltersComponent } from '../../components/receivable-filters/receivable-filters.component';
import { ReceivableListComponent } from '../../components/receivable-list/receivable-list.component';
import { ReceivableReceiveFormComponent } from '../../components/receivable-receive-form/receivable-receive-form.component';
import { ReceivableSummaryCardsComponent } from '../../components/receivable-summary-cards/receivable-summary-cards.component';

const SEARCH_DEBOUNCE_MS = 300;

/**
 * Accounts receivable: the installments of sales that reach the store after the day of the sale. The smart
 * component of the module: it owns the filter, the search and the page, and hands plain data down. Filtering
 * and paging happen on the API, since a store accumulates installments month after month.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslatePipe,
    ReceivableSummaryCardsComponent,
    ReceivableFiltersComponent,
    ReceivableListComponent,
  ],
  templateUrl: './receivables.component.html',
  styleUrl: './receivables.component.scss',
})
export class ReceivablesComponent implements OnDestroy {
  private readonly facade = inject(ReceivableFacade);
  private readonly sidebar = inject(DetailsSidebarService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly translate = inject(TranslateService);

  protected readonly items = toSignal(this.facade.items$, { initialValue: [] as Receivable[] });
  protected readonly summary = toSignal(this.facade.summary$, { initialValue: null as ReceivableSummary | null });
  protected readonly totalCount = toSignal(this.facade.totalCount$, { initialValue: 0 });
  protected readonly isLoading = toSignal(this.facade.isLoading$, { initialValue: false });

  protected readonly filter = signal<ReceivableFilter>('open');
  protected readonly search = signal('');
  protected readonly rows = signal(DEFAULT_RECEIVABLE_PAGE_SIZE);
  protected readonly first = signal(0);

  protected readonly chips = computed<ReceivableFilterChip[]>(() => {
    const summary = this.summary();
    return [
      { value: 'open', labelKey: 'receivable.filters.open', count: null },
      { value: 'overdue', labelKey: 'receivable.filters.overdue', count: summary?.overdueCount ?? null },
      {
        value: 'pending',
        labelKey: 'receivable.filters.pending',
        count: summary ? summary.pendingCount + summary.overdueCount : null,
      },
      { value: 'scheduled', labelKey: 'receivable.filters.scheduled', count: summary?.scheduledCount ?? null },
      { value: 'received', labelKey: 'receivable.filters.received', count: null },
      { value: 'all', labelKey: 'receivable.filters.all', count: null },
    ];
  });

  private readonly searchTerms = new Subject<string>();

  constructor() {
    // The table's first lazy load fetches the first page: nothing is loaded here.
    this.searchTerms
      .pipe(debounceTime(SEARCH_DEBOUNCE_MS), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe(term => {
        this.search.set(term);
        this.goToFirstPage();
      });
  }

  ngOnDestroy(): void {
    this.facade.clearSelected();
  }

  protected onFilterChange(filter: ReceivableFilter): void {
    this.filter.set(filter);
    this.goToFirstPage();
  }

  protected onSearchChange(term: string): void {
    this.searchTerms.next(term.trim());
  }

  protected onPageChange({ first, rows }: { first: number; rows: number }): void {
    this.first.set(first);
    this.rows.set(rows);
    this.load();
  }

  protected onReceive(item: Receivable): void {
    this.facade.select(item);
    this.sidebar.openDrawer(ReceivableReceiveFormComponent, {
      title: 'receivable.receive.title',
      subtitle: 'receivable.receive.subtitle',
      mode: 'edit',
    });
  }

  protected onReverse({ item, event }: { item: Receivable; event: Event }): void {
    this.confirmation.confirm({
      target: event.currentTarget as EventTarget,
      message: this.translate.instant('receivable.list.reverseConfirm'),
      icon: 'pi pi-info-circle',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', outlined: true },
      acceptLabel: this.translate.instant('receivable.list.reverseAccept'),
      rejectLabel: this.translate.instant('receivable.list.reverseReject'),
      accept: () => this.facade.reverse(item.id),
    });
  }

  private goToFirstPage(): void {
    this.first.set(0);
    this.load();
  }

  private load(): void {
    this.facade.loadPage({
      filter: this.filter(),
      search: this.search() || null,
      page: Math.floor(this.first() / this.rows()) + 1,
      pageSize: this.rows(),
    });
  }
}
