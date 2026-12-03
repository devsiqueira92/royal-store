import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TagModule } from 'primeng/tag';
import { TranslatePipe } from '@ngx-translate/core';
import { SaleDetails } from '../../interfaces/sale-details.interface';

export type SaleParties = Pick<SaleDetails, 'sellerName' | 'customerName' | 'customerLoyaltyTierName'>;

/** Who bought and who sold. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-sale-parties',
  imports: [TagModule, TranslatePipe],
  templateUrl: './sale-parties.component.html',
  styleUrl: './sale-parties.component.scss',
})
export class SalePartiesComponent {
  readonly parties = input.required<SaleParties>();
}
