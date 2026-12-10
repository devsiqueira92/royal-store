import { HttpClient, HttpContext } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { environment } from '../../../environments/environment';
import { BYPASS_GLOBAL_ERROR } from '@app/core/auth/interceptor/bypass-error.context';
import { FEATURE_FLAGS } from '@app/core/feature-flags/feature-flags';
import { BillingAccess, SubscriptionAccess } from './billing-access.interface';

/**
 * Whether the store is behind on payment, for the banner every screen shows. The API enforces it on its own
 * (writes answer 402); this only explains it. Loaded by the layout, and again whenever a write is refused or the
 * subscription is reloaded (a payment unlocks the store).
 */
@Injectable({ providedIn: 'root' })
export class BillingAccessService {
  private readonly http = inject(HttpClient);
  private readonly flags = inject(FEATURE_FLAGS);
  private readonly url = `${environment.apiUrl}/api/billing/access`;
  private readonly quiet = { context: new HttpContext().set(BYPASS_GLOBAL_ERROR, true) };

  private readonly state = signal<BillingAccess | null>(null);

  readonly current = this.state.asReadonly();
  readonly level = computed(() => this.state()?.access ?? SubscriptionAccess.Full);
  readonly isReadOnly = computed(() => this.level() === SubscriptionAccess.ReadOnly);

  load(): void {
    if (!this.flags.accountBilling) {
      return;
    }

    // A failure keeps what is known: the banner is a hint, never the gate.
    this.http.get<BillingAccess>(this.url, this.quiet).subscribe({
      next: (access) => this.state.set(access),
      error: () => undefined,
    });
  }

  /** A write was refused (402): show it at once, then read the dates the banner needs. */
  markReadOnly(): void {
    this.state.update((current) =>
      current
        ? { ...current, access: SubscriptionAccess.ReadOnly }
        : {
            access: SubscriptionAccess.ReadOnly,
            status: null,
            pastDueSince: null,
            readOnlyFrom: null,
            canManageBilling: false,
          },
    );
    this.load();
  }
}
