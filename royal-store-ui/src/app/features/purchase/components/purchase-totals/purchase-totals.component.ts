import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { TranslatePipe } from '@ngx-translate/core';
import { PurchaseTotals } from '../../utils/purchase-totals.util';

/** Subtotal, freight, discount and total of a purchase. Presentational. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-purchase-totals',
  imports: [CurrencyPipe, TranslatePipe],
  templateUrl: './purchase-totals.component.html',
  styleUrl: './purchase-totals.component.scss',
})
export class PurchaseTotalsComponent {
  readonly totals = input.required<PurchaseTotals>();
  readonly itemCount = input(0);
}
