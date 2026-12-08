import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { InputNumberModule } from 'primeng/inputnumber';
import { TableModule } from 'primeng/table';
import { MAX_LABEL_QUANTITY } from '../../utils/label-print.util';

/** One table row: a print line with the amount currently chosen for it. */
export interface LabelQuantityRow {
  key: string;
  name: string;
  sku: string;
  quantity: number;
  defaultQuantity: number;
}

export interface LabelQuantityChange {
  key: string;
  quantity: number;
}

/**
 * Presentational: the products picked for printing, one row per variant, with an
 * editable amount of labels each. Emits every change; the page stores it.
 */
@Component({
  selector: 'app-label-quantities-table',
  imports: [FormsModule, TranslatePipe, InputNumberModule, TableModule],
  templateUrl: './label-quantities-table.component.html',
  styleUrl: './label-quantities-table.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LabelQuantitiesTableComponent {
  rows = input.required<LabelQuantityRow[]>();
  loading = input(false);

  quantityChanged = output<LabelQuantityChange>();

  protected readonly maxQuantity = MAX_LABEL_QUANTITY;

  protected onQuantity(row: LabelQuantityRow, value: number | null): void {
    // A cleared field means "no labels" rather than "back to the default".
    const quantity = Math.min(Math.max(Math.trunc(value ?? 0), 0), MAX_LABEL_QUANTITY);
    if (quantity !== row.quantity) {
      this.quantityChanged.emit({ key: row.key, quantity });
    }
  }
}
