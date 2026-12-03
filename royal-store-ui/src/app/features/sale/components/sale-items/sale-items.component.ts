import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { SaleItemDetails } from '../../interfaces/sale-item-details.interface';

/** What was sold. On narrow screens the unit price moves under the product's name. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-sale-items',
  imports: [CurrencyPipe, DecimalPipe, TranslatePipe],
  templateUrl: './sale-items.component.html',
  styleUrl: './sale-items.component.scss',
})
export class SaleItemsComponent {
  readonly items = input.required<SaleItemDetails[]>();
}
