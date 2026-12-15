import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { SkeletonModule } from 'primeng/skeleton';
import { customerLink } from '@app/features/customer/utils/customer-link.util';
import { RFM_SEGMENT_ICONS } from '@app/features/customer/utils/rfm-segment.util';
import { AtRiskCustomers } from '../../interfaces/home.interface';

/** RFM "at risk" customers — used to buy often or a lot, not back for a while. The most valuable first. Presentational. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-dashboard-at-risk-customers',
  imports: [CurrencyPipe, DecimalPipe, RouterLink, TranslatePipe, ButtonModule, SkeletonModule],
  templateUrl: './dashboard-at-risk-customers.component.html',
  styleUrl: './dashboard-at-risk-customers.component.scss',
})
export class DashboardAtRiskCustomersComponent {
  readonly atRisk = input<AtRiskCustomers | null>(null);
  readonly loading = input(false);
  readonly error = input<string | null>(null);
  readonly retry = output<void>();

  protected readonly icon = RFM_SEGMENT_ICONS.atRisk;
  protected readonly customerLink = customerLink;
}
