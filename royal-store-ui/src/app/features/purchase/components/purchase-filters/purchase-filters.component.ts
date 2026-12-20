import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { DatePickerModule } from 'primeng/datepicker';
import { SelectModule } from 'primeng/select';
import { Options } from '@app/shared/interceptors/options.interface';
import { PurchaseStatusChip, PurchaseStatusFilter } from '../../interfaces/purchase.interface';

/** Status chips, supplier and period. Presentational: the page builds the filter and loads. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-purchase-filters',
  imports: [FormsModule, TranslatePipe, DatePickerModule, SelectModule],
  templateUrl: './purchase-filters.component.html',
  styleUrl: './purchase-filters.component.scss',
})
export class PurchaseFiltersComponent {
  readonly chips = input.required<PurchaseStatusChip[]>();
  readonly status = input.required<PurchaseStatusFilter>();
  readonly suppliers = input.required<Options[]>();
  readonly supplierId = input<string | null>(null);
  readonly from = input<Date | null>(null);
  readonly to = input<Date | null>(null);

  readonly statusChange = output<PurchaseStatusFilter>();
  readonly supplierChange = output<string | null>();
  readonly fromChange = output<Date | null>();
  readonly toChange = output<Date | null>();
}
