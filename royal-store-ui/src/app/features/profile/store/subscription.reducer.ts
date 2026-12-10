import { createFeature, createReducer, on } from '@ngrx/store';
import { AuthActions } from '@app/core/auth/store/auth.actions';
import {
  AddonCatalogItem,
  InvoicePayment,
  PaymentMethodSession,
  Subscription,
  SubscriptionAddon,
} from '../interfaces/subscription.interface';
import { SubscriptionActions } from './subscription.actions';

export type SubscriptionLoadStatus = 'idle' | 'loading' | 'loaded' | 'error';

/** `addon:<code>` while that add-on is being added or removed; `invoice:<id>` while its payment opens. */
export type SubscriptionRequest =
  | 'redeemCoupon'
  | 'openPortal'
  | 'openPaymentMethod'
  | 'cancelSubscription'
  | 'resumeSubscription'
  | `addon:${string}`
  | `invoice:${string}`;

export interface SubscriptionState {
  /** `loaded` + null: the store has no subscription yet (API 404). */
  subscription: Subscription | null;
  addons: AddonCatalogItem[];
  subscriptionStatus: SubscriptionLoadStatus;
  addonsStatus: SubscriptionLoadStatus;
  /** Open embedded Checkout (card form dialog); null when closed. */
  paymentSession: PaymentMethodSession | null;
  /** Open invoice payment (Payment Element dialog); null when closed. */
  invoicePayment: InvoicePayment | null;
  pending: readonly SubscriptionRequest[];
  error: string | null;
}

export const initialSubscriptionState: SubscriptionState = {
  subscription: null,
  addons: [],
  subscriptionStatus: 'idle',
  addonsStatus: 'idle',
  paymentSession: null,
  invoicePayment: null,
  pending: [],
  error: null,
};

const start = (state: SubscriptionState, request: SubscriptionRequest): SubscriptionState => ({
  ...state,
  pending: state.pending.includes(request) ? state.pending : [...state.pending, request],
  error: null,
});

const finish = (
  state: SubscriptionState,
  request: SubscriptionRequest,
  error: string | null = null,
): SubscriptionState => ({
  ...state,
  pending: state.pending.filter(p => p !== request),
  error,
});

/** Replaces (or appends) the add-on the API answered with, so the list reflects it at once. */
const withAddon = (subscription: Subscription | null, addon: SubscriptionAddon): Subscription | null =>
  subscription && {
    ...subscription,
    addons: [...subscription.addons.filter(a => a.code !== addon.code), addon],
  };

export const subscriptionFeature = createFeature({
  name: 'subscription',
  reducer: createReducer(
    initialSubscriptionState,

    on(SubscriptionActions.loadSubscription, (state): SubscriptionState => ({
      ...state,
      subscriptionStatus: 'loading',
    })),
    on(SubscriptionActions.loadSubscriptionSuccess, (state, { subscription }): SubscriptionState => ({
      ...state,
      subscription,
      subscriptionStatus: 'loaded',
    })),
    on(SubscriptionActions.loadSubscriptionFailure, (state, { error }): SubscriptionState => ({
      ...state,
      error,
      subscriptionStatus: 'error',
    })),

    on(SubscriptionActions.loadAddons, (state): SubscriptionState => ({ ...state, addonsStatus: 'loading' })),
    on(SubscriptionActions.loadAddonsSuccess, (state, { addons }): SubscriptionState => ({
      ...state,
      addons,
      addonsStatus: 'loaded',
    })),
    on(SubscriptionActions.loadAddonsFailure, (state, { error }): SubscriptionState => ({
      ...state,
      error,
      addonsStatus: 'error',
    })),

    on(SubscriptionActions.addAddon, SubscriptionActions.removeAddon, (state, { addonCode }): SubscriptionState =>
      start(state, `addon:${addonCode}`),
    ),
    on(
      SubscriptionActions.addAddonSuccess,
      SubscriptionActions.removeAddonSuccess,
      (state, { addon }): SubscriptionState => ({
        ...finish(state, `addon:${addon.code}`),
        subscription: withAddon(state.subscription, addon),
      }),
    ),
    on(
      SubscriptionActions.addAddonFailure,
      SubscriptionActions.removeAddonFailure,
      (state, { addonCode, error }): SubscriptionState => finish(state, `addon:${addonCode}`, error),
    ),

    on(SubscriptionActions.redeemCoupon, (state): SubscriptionState => start(state, 'redeemCoupon')),
    on(SubscriptionActions.redeemCouponSuccess, (state, { discount }): SubscriptionState => ({
      ...finish(state, 'redeemCoupon'),
      subscription: state.subscription && {
        ...state.subscription,
        discounts: [...state.subscription.discounts, discount],
      },
    })),
    on(SubscriptionActions.redeemCouponFailure, (state, { error }): SubscriptionState =>
      finish(state, 'redeemCoupon', error),
    ),

    on(SubscriptionActions.openPortal, (state): SubscriptionState => start(state, 'openPortal')),
    // The portal opens in a new tab: the button is free again.
    on(SubscriptionActions.openPortalSuccess, (state): SubscriptionState => finish(state, 'openPortal')),
    on(SubscriptionActions.openPortalFailure, (state, { error }): SubscriptionState =>
      finish(state, 'openPortal', error),
    ),

    on(SubscriptionActions.openPaymentMethod, (state): SubscriptionState => start(state, 'openPaymentMethod')),
    on(SubscriptionActions.openPaymentMethodSuccess, (state, { session }): SubscriptionState => ({
      ...finish(state, 'openPaymentMethod'),
      paymentSession: session,
    })),
    on(SubscriptionActions.openPaymentMethodFailure, (state, { error }): SubscriptionState =>
      finish(state, 'openPaymentMethod', error),
    ),
    on(
      SubscriptionActions.paymentMethodCompleted,
      SubscriptionActions.closePaymentMethod,
      (state): SubscriptionState => ({ ...state, paymentSession: null }),
    ),

    on(SubscriptionActions.openInvoicePayment, (state, { invoiceId }): SubscriptionState =>
      start(state, `invoice:${invoiceId}`),
    ),
    on(SubscriptionActions.openInvoicePaymentSuccess, (state, { payment }): SubscriptionState => ({
      ...finish(state, `invoice:${payment.invoiceId}`),
      invoicePayment: payment,
    })),
    on(SubscriptionActions.openInvoicePaymentFailure, (state, { invoiceId, error }): SubscriptionState =>
      finish(state, `invoice:${invoiceId}`, error),
    ),
    on(
      SubscriptionActions.invoicePaymentCompleted,
      SubscriptionActions.closeInvoicePayment,
      (state): SubscriptionState => ({ ...state, invoicePayment: null }),
    ),

    on(SubscriptionActions.cancelSubscription, (state): SubscriptionState => start(state, 'cancelSubscription')),
    on(SubscriptionActions.cancelSubscriptionSuccess, (state): SubscriptionState => ({
      ...finish(state, 'cancelSubscription'),
      subscription: state.subscription && { ...state.subscription, cancelAtPeriodEnd: true },
    })),
    on(SubscriptionActions.cancelSubscriptionFailure, (state, { error }): SubscriptionState =>
      finish(state, 'cancelSubscription', error),
    ),

    on(SubscriptionActions.resumeSubscription, (state): SubscriptionState => start(state, 'resumeSubscription')),
    on(SubscriptionActions.resumeSubscriptionSuccess, (state): SubscriptionState => ({
      ...finish(state, 'resumeSubscription'),
      subscription: state.subscription && { ...state.subscription, cancelAtPeriodEnd: false },
    })),
    on(SubscriptionActions.resumeSubscriptionFailure, (state, { error }): SubscriptionState =>
      finish(state, 'resumeSubscription', error),
    ),

    on(AuthActions.logout, (): SubscriptionState => initialSubscriptionState),
  ),
});
