import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { SubscriptionStatus } from '@app/features/profile/interfaces/subscription.interface';
import { BillingAccessService } from '../billing-access.service';
import { SubscriptionAccess } from '../billing-access.interface';

type BannerKind = 'warning' | 'readOnly' | 'ended';

/** Shown on every screen while the store is behind on payment, or its subscription ended. */
@Component({
  selector: 'app-billing-access-banner',
  imports: [DatePipe, RouterLink, TranslatePipe, ButtonModule],
  templateUrl: './billing-access-banner.component.html',
  styleUrl: './billing-access-banner.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BillingAccessBannerComponent {
  private readonly billingAccess = inject(BillingAccessService);

  protected readonly access = this.billingAccess.current;

  protected readonly kind = computed<BannerKind | null>(() => {
    const access = this.access();
    if (!access || access.access === SubscriptionAccess.Full) {
      return null;
    }
    if (access.access === SubscriptionAccess.Warning) {
      return 'warning';
    }
    const behind = access.status === SubscriptionStatus.PastDue || access.status === SubscriptionStatus.Unpaid;
    return behind || access.status === null ? 'readOnly' : 'ended';
  });
}
