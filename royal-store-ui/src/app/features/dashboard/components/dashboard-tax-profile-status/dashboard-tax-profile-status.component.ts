import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { SkeletonModule } from 'primeng/skeleton';
import { TaxProfileStatus } from '../../interfaces/home.interface';

/**
 * Whether the store has a tax profile. Without one, products carry no CFOP/CST rules for the NFC-e,
 * so the card turns into a warning with a shortcut to register it. Presentational.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-dashboard-tax-profile-status',
  imports: [RouterLink, TranslatePipe, ButtonModule, SkeletonModule],
  templateUrl: './dashboard-tax-profile-status.component.html',
  styleUrl: './dashboard-tax-profile-status.component.scss',
})
export class DashboardTaxProfileStatusComponent {
  readonly status = input.required<TaxProfileStatus>();
  /** Active profiles. */
  readonly count = input(0);
  readonly retry = output<void>();
}
