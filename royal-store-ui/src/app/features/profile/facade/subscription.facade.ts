import { inject, Injectable, Signal } from '@angular/core';
import { Store } from '@ngrx/store';
import { SubscriptionActions } from '../store/subscription.actions';
import { SubscriptionRequest } from '../store/subscription.reducer';
import {
  selectAddonViews,
  selectInvoicePayment,
  selectIsPending,
  selectPaymentSession,
  selectPending,
  selectPendingAddonCodes,
  selectSubscription,
  selectSubscriptionSettled,
  selectSubscriptionStatus,
} from '../store/subscription.selectors';

/** Signal-based entry point to the subscription store (`api/billing/*`). */
@Injectable({ providedIn: 'root' })
export class SubscriptionFacade {
  private readonly store = inject(Store);

  readonly subscription = this.store.selectSignal(selectSubscription);
  readonly subscriptionStatus = this.store.selectSignal(selectSubscriptionStatus);
  readonly addons = this.store.selectSignal(selectAddonViews);
  readonly pendingAddonCodes = this.store.selectSignal(selectPendingAddonCodes);
  readonly settled = this.store.selectSignal(selectSubscriptionSettled);
  /** Open embedded Checkout, or null. */
  readonly paymentSession = this.store.selectSignal(selectPaymentSession);
  /** Open invoice payment, or null. */
  readonly invoicePayment = this.store.selectSignal(selectInvoicePayment);
  readonly pendingRequests = this.store.selectSignal(selectPending);

  pending(request: SubscriptionRequest): Signal<boolean> {
    return this.store.selectSignal(selectIsPending(request));
  }

  load(): void {
    this.store.dispatch(SubscriptionActions.loadSubscription());
    this.store.dispatch(SubscriptionActions.loadAddons());
  }

  addAddon(addonCode: string): void {
    this.store.dispatch(SubscriptionActions.addAddon({ addonCode }));
  }

  removeAddon(addonCode: string): void {
    this.store.dispatch(SubscriptionActions.removeAddon({ addonCode }));
  }

  redeemCoupon(code: string): void {
    this.store.dispatch(SubscriptionActions.redeemCoupon({ code }));
  }

  openPortal(): void {
    this.store.dispatch(SubscriptionActions.openPortal());
  }

  openPaymentMethod(): void {
    this.store.dispatch(SubscriptionActions.openPaymentMethod());
  }

  paymentMethodCompleted(): void {
    this.store.dispatch(SubscriptionActions.paymentMethodCompleted());
  }

  closePaymentMethod(): void {
    this.store.dispatch(SubscriptionActions.closePaymentMethod());
  }

  openInvoicePayment(invoiceId: string, number: string): void {
    this.store.dispatch(SubscriptionActions.openInvoicePayment({ invoiceId, number }));
  }

  invoicePaymentCompleted(): void {
    this.store.dispatch(SubscriptionActions.invoicePaymentCompleted());
  }

  closeInvoicePayment(): void {
    this.store.dispatch(SubscriptionActions.closeInvoicePayment());
  }

  cancelSubscription(): void {
    this.store.dispatch(SubscriptionActions.cancelSubscription());
  }

  resumeSubscription(): void {
    this.store.dispatch(SubscriptionActions.resumeSubscription());
  }
}
