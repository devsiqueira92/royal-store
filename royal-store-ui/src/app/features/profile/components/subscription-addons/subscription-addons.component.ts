import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { ADDON_STATUS_KEYS, AddonStatus, AddonView } from '../../interfaces/subscription.interface';

type TagSeverity = 'success' | 'warn' | 'secondary' | 'info';

const ADDON_SEVERITY: Record<AddonStatus, TagSeverity> = {
  [AddonStatus.PendingActivation]: 'info',
  [AddonStatus.Active]: 'success',
  [AddonStatus.PendingRemoval]: 'warn',
  [AddonStatus.Removed]: 'secondary',
};

/**
 * Integrations (add-ons) the store can contract. A request is "pending" until the provider confirms it
 * (webhook); the list shows that state and offers no action on it. Presentational.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-subscription-addons',
  imports: [CurrencyPipe, TranslatePipe, ButtonModule, TagModule],
  templateUrl: './subscription-addons.component.html',
  styleUrl: './subscription-addons.component.scss',
})
export class SubscriptionAddonsComponent {
  readonly addons = input.required<AddonView[]>();
  readonly pendingCodes = input<string[]>([]);
  /** False while the subscription cannot change (provisioning, canceled…): buttons disabled. */
  readonly changeable = input<boolean>(false);

  readonly add = output<string>();
  readonly remove = output<AddonView>();
  readonly refresh = output<void>();

  protected readonly statusKeys = ADDON_STATUS_KEYS;
  protected readonly severity = ADDON_SEVERITY;
  protected readonly AddonStatus = AddonStatus;
}
