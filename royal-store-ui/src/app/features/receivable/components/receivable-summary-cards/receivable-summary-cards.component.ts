import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { SkeletonModule } from 'primeng/skeleton';
import { ReceivableSummary } from '../../interfaces/receivable.interface';

/** Overdue, owed by customers, expected from acquirers and received this month. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-receivable-summary-cards',
  imports: [CurrencyPipe, TranslatePipe, SkeletonModule],
  templateUrl: './receivable-summary-cards.component.html',
  styleUrl: './receivable-summary-cards.component.scss',
})
export class ReceivableSummaryCardsComponent {
  readonly summary = input<ReceivableSummary | null>(null);
  readonly loading = input<boolean>(false);
}
