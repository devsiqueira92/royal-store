import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { TableLazyLoadEvent, TableModule } from 'primeng/table';
import { TooltipModule } from 'primeng/tooltip';
import { PlainDatePipe } from '@app/shared/pipes/plain-date.pipe';
import { Receivable } from '../../interfaces/receivable.interface';

/** How a row reads against today. */
type DueTone = 'overdue' | 'today' | 'upcoming' | 'received';

const MS_PER_DAY = 86_400_000;

/** Days from today to `iso` (`yyyy-MM-dd`), both as calendar days in the browser. */
const daysUntil = (iso: string): number => {
  const [year, month, day] = iso.split('-').map(Number);
  const now = new Date();
  return Math.round(
    (Date.UTC(year, month - 1, day) - Date.UTC(now.getFullYear(), now.getMonth(), now.getDate())) / MS_PER_DAY,
  );
};

/**
 * The accounts receivable, one page at a time. Presentational: it renders the rows it is given and reports
 * the page asked for and what was clicked; the page loads.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-receivable-list',
  imports: [CurrencyPipe, DatePipe, RouterLink, TranslatePipe, TableModule, ButtonModule, TooltipModule, PlainDatePipe],
  templateUrl: './receivable-list.component.html',
  styleUrl: './receivable-list.component.scss',
})
export class ReceivableListComponent {
  readonly items = input.required<Receivable[]>();
  readonly loading = input<boolean>(false);
  readonly totalCount = input<number>(0);
  readonly rows = input.required<number>();
  /** Index of the first row on screen, for the paginator. */
  readonly first = input<number>(0);

  readonly pageChange = output<{ first: number; rows: number }>();
  readonly receive = output<Receivable>();
  /** With the click event: the page anchors its confirmation to the button pressed. */
  readonly reverse = output<{ item: Receivable; event: Event }>();

  protected tone(item: Receivable): DueTone {
    if (item.status === 'received') {
      return 'received';
    }
    if (item.isOverdue) {
      return 'overdue';
    }
    return daysUntil(item.dueDate) === 0 ? 'today' : 'upcoming';
  }

  protected daysUntil(item: Receivable): number {
    return daysUntil(item.dueDate);
  }

  protected onLazyLoad(event: TableLazyLoadEvent): void {
    this.pageChange.emit({ first: event.first ?? 0, rows: event.rows ?? this.rows() });
  }
}
