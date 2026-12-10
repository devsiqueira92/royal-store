import { createActionGroup, emptyProps, props } from '@ngrx/store';
import {
  AddonCatalogItem,
  InvoicePayment,
  PaymentMethodSession,
  Subscription,
  SubscriptionAddon,
  SubscriptionDiscount,
} from '../interfaces/subscription.interface';

/** `error` is the API error code (`coupon.expired`…) or `unknown`. */
export const SubscriptionActions = createActionGroup({
  source: 'Subscription',
  events: {
    'Load Subscription': emptyProps(),
    'Load Subscription Success': props<{ subscription: Subscription | null }>(),
    'Load Subscription Failure': props<{ error: string }>(),

    'Load Addons': emptyProps(),
    'Load Addons Success': props<{ addons: AddonCatalogItem[] }>(),
    'Load Addons Failure': props<{ error: string }>(),

    'Add Addon': props<{ addonCode: string }>(),
    'Add Addon Success': props<{ addon: SubscriptionAddon }>(),
    'Add Addon Failure': props<{ addonCode: string; error: string }>(),

    'Remove Addon': props<{ addonCode: string }>(),
    'Remove Addon Success': props<{ addon: SubscriptionAddon }>(),
    'Remove Addon Failure': props<{ addonCode: string; error: string }>(),

    'Redeem Coupon': props<{ code: string }>(),
    'Redeem Coupon Success': props<{ discount: SubscriptionDiscount }>(),
    'Redeem Coupon Failure': props<{ error: string }>(),

    'Open Portal': emptyProps(),
    'Open Portal Success': props<{ url: string }>(),
    'Open Portal Failure': props<{ error: string }>(),

    'Open Payment Method': emptyProps(),
    'Open Payment Method Success': props<{ session: PaymentMethodSession }>(),
    'Open Payment Method Failure': props<{ error: string }>(),
    /** The store finished the embedded form; the card is applied when the webhook arrives. */
    'Payment Method Completed': emptyProps(),
    'Close Payment Method': emptyProps(),

    'Open Invoice Payment': props<{ invoiceId: string; number: string }>(),
    'Open Invoice Payment Success': props<{ payment: InvoicePayment }>(),
    'Open Invoice Payment Failure': props<{ invoiceId: string; error: string }>(),
    /** Stripe confirmed the payment; the invoice turns paid when `invoice.paid` arrives. */
    'Invoice Payment Completed': emptyProps(),
    'Close Invoice Payment': emptyProps(),

    'Cancel Subscription': emptyProps(),
    'Cancel Subscription Success': emptyProps(),
    'Cancel Subscription Failure': props<{ error: string }>(),

    'Resume Subscription': emptyProps(),
    'Resume Subscription Success': emptyProps(),
    'Resume Subscription Failure': props<{ error: string }>(),
  },
});
