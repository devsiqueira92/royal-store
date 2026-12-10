import { HttpClient, HttpContext } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { BYPASS_GLOBAL_ERROR } from '@app/core/auth/interceptor/bypass-error.context';
import {
  AddonCatalogItem,
  InvoicePaymentResponse,
  PaymentMethodSession,
  PortalSession,
  Subscription,
  SubscriptionAddon,
  SubscriptionDiscount,
} from '../interfaces/subscription.interface';

/**
 * `api/billing/*`: the store's own subscription (admin only). Every call skips the global error
 * toast: the tab shows its own, translated from the API error code.
 */
@Injectable({ providedIn: 'root' })
export class SubscriptionService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiUrl}/api/billing`;
  private readonly quiet = { context: new HttpContext().set(BYPASS_GLOBAL_ERROR, true) };

  getSubscription(): Observable<Subscription> {
    return this.http.get<Subscription>(`${this.apiUrl}/subscription`, this.quiet);
  }

  getAvailableAddons(): Observable<AddonCatalogItem[]> {
    return this.http.get<AddonCatalogItem[]>(`${this.apiUrl}/addons`, this.quiet);
  }

  addAddon(addonCode: string): Observable<SubscriptionAddon> {
    return this.http.post<SubscriptionAddon>(`${this.apiUrl}/subscription/addons`, { addonCode }, this.quiet);
  }

  removeAddon(addonCode: string): Observable<SubscriptionAddon> {
    return this.http.delete<SubscriptionAddon>(
      `${this.apiUrl}/subscription/addons/${encodeURIComponent(addonCode)}`,
      this.quiet,
    );
  }

  redeemCoupon(code: string): Observable<SubscriptionDiscount> {
    return this.http.post<SubscriptionDiscount>(`${this.apiUrl}/subscription/coupons`, { code }, this.quiet);
  }

  createPortalSession(): Observable<PortalSession> {
    return this.http.post<PortalSession>(`${this.apiUrl}/portal-session`, {}, this.quiet);
  }

  /** Embedded Stripe Checkout (setup mode): the store saves the card its subscription is charged on. */
  createPaymentMethodSession(): Observable<PaymentMethodSession> {
    return this.http.post<PaymentMethodSession>(`${this.apiUrl}/payment-method-session`, {}, this.quiet);
  }

  /** The open invoice's payment, for the Payment Element. */
  createInvoicePayment(invoiceId: string): Observable<InvoicePaymentResponse> {
    return this.http.post<InvoicePaymentResponse>(
      `${this.apiUrl}/invoices/${encodeURIComponent(invoiceId)}/payment`,
      {},
      this.quiet,
    );
  }

  /** Ends the subscription at the end of the paid period. */
  cancelSubscription(): Observable<void> {
    return this.http.post<void>(`${this.apiUrl}/subscription/cancel`, {}, this.quiet);
  }

  /** Withdraws a scheduled cancellation. */
  resumeSubscription(): Observable<void> {
    return this.http.post<void>(`${this.apiUrl}/subscription/resume`, {}, this.quiet);
  }
}
