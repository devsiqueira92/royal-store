import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { SkeletonModule } from 'primeng/skeleton';
import { PlainDatePipe } from '@app/shared/pipes/plain-date.pipe';
import { ExpenseListItem } from '@app/features/expense/interfaces/expense.interface';
import { UpcomingExpenses } from '../../interfaces/home.interface';
import { daysUntil } from '../../utils/dashboard.util';

/** Payables overdue or about to fall due, most urgent first. Presentational. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-dashboard-upcoming-payables',
  imports: [CurrencyPipe, RouterLink, TranslatePipe, ButtonModule, SkeletonModule, PlainDatePipe],
  templateUrl: './dashboard-upcoming-payables.component.html',
  styleUrl: './dashboard-upcoming-payables.component.scss',
})
export class DashboardUpcomingPayablesComponent {
  readonly upcoming = input<UpcomingExpenses | null>(null);
  readonly loading = input(false);
  readonly error = input<string | null>(null);
  readonly retry = output<void>();

  protected daysUntil(item: ExpenseListItem): number {
    return daysUntil(item.dueDate);
  }
}
