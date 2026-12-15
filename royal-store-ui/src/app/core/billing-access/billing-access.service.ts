import { HttpClient, HttpContext } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { catchError, finalize, map, Observable, of, shareReplay, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { BYPASS_GLOBAL_ERROR } from '@app/core/auth/interceptor/bypass-error.context';
import { FEATURE_FLAGS } from '@app/core/feature-flags/feature-flags';
import { BillingAccess, FISCAL_ADDON_CODE, SubscriptionAccess } from './billing-access.interface';

/**
 * Whether the store is behind on payment, for the banner every screen shows, and which add-ons it may use (the
 * fiscal module's screens). The API enforces both on its own (writes answer 402, fiscal calls 403); this only
 * explains them. Loaded by the layout, and again whenever a write is refused or the subscription is reloaded (a
 * payment unlocks the store, an add-on is contracted or removed).
 */
@Injectable({ providedIn: 'root' })
export class BillingAccessService {
  private readonly http = inject(HttpClient);
  private readonly flags = inject(FEATURE_FLAGS);
  private readonly url = `${environment.apiUrl}/api/billing/access`;
  private readonly quiet = { context: new HttpContext().set(BYPASS_GLOBAL_ERROR, true) };

  private readonly state = signal<BillingAccess | null>(null);
  /** The request in flight, shared by the layout and the guards that wait for it. */
  private pending$: Observable<BillingAccess | null> | null = null;

  readonly current = this.state.asReadonly();
  readonly level = computed(() => this.state()?.access ?? SubscriptionAccess.Full);
  readonly isReadOnly = computed(() => this.level() === SubscriptionAccess.ReadOnly);
  /** The store may issue NF-e/NFC-e: the fiscal screens exist and it contracted the module. */
  readonly fiscalIssuing = computed(() => this.flags.fiscal && this.hasAddon(this.state(), FISCAL_ADDON_CODE));

  load(): void {
    this.fetch().subscribe();
  }

  /** Whether the store may issue, once known: for the guards of the fiscal screens, opened before the layout loads. */
  canIssueFiscal(): Observable<boolean> {
    if (!this.flags.fiscal) {
      return of(false);
    }
    const known = this.state();
    return known ? of(this.hasAddon(known, FISCAL_ADDON_CODE)) : this.fetch().pipe(
      map(access => this.hasAddon(access, FISCAL_ADDON_CODE)),
    );
  }

  private fetch(): Observable<BillingAccess | null> {
    if (!this.flags.accountBilling && !this.flags.fiscal) {
      return of(null);
    }

    // A failure keeps what is known: the banner is a hint, never the gate.
    this.pending$ ??= this.http.get<BillingAccess>(this.url, this.quiet).pipe(
      tap(access => this.state.set(access)),
      catchError(() => of(this.state())),
      finalize(() => (this.pending$ = null)),
      shareReplay(1),
    );
    return this.pending$;
  }

  private hasAddon(access: BillingAccess | null, code: string): boolean {
    return access?.addons?.includes(code) ?? false;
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
            addons: [],
          },
    );
    this.load();
  }
}
