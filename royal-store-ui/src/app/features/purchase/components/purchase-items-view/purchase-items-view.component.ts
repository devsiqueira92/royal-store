import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { TranslatePipe } from '@ngx-translate/core';
import { TableModule } from 'primeng/table';
import { PurchaseItem } from '../../interfaces/purchase.interface';

/**
 * The lines of a purchase that is no longer a draft. Once received, each shows its share of freight and
 * discount and the landed unit cost that went into the product's average. Presentational.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-purchase-items-view',
  imports: [CurrencyPipe, DecimalPipe, TranslatePipe, TableModule],
  templateUrl: './purchase-items-view.component.html',
  styleUrl: './purchase-items-view.component.scss',
})
export class PurchaseItemsViewComponent {
  readonly items = input.required<PurchaseItem[]>();
  /** Allocations exist only once received. */
  readonly showAllocation = input(false);
}
