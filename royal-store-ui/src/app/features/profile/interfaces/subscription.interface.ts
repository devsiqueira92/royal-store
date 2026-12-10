/**
 * `api/billing/*`. Enums travel as numbers (the API has no string enum converter); the `*_KEYS`
 * arrays map them, by index, to the keys used for i18n and styling.
 */

export const SUBSCRIPTION_STATUS_KEYS = [
  'pendingProvisioning',
  'trialing',
  'active',
  'pastDue',
  'unpaid',
  'canceled',
  'incomplete',
  'paused',
] as const;
export type SubscriptionStatusKey = (typeof SUBSCRIPTION_STATUS_KEYS)[number];

export const ADDON_STATUS_KEYS = ['pendingActivation', 'active', 'pendingRemoval', 'removed'] as const;
export type AddonStatusKey = (typeof ADDON_STATUS_KEYS)[number];

export const COUPON_KIND_KEYS = ['lifetime', 'campaign'] as const;
export type CouponKindKey = (typeof COUPON_KIND_KEYS)[number];

export const DISCOUNT_STATUS_KEYS = ['pending', 'active', 'ended'] as const;
export type DiscountStatusKey = (typeof DISCOUNT_STATUS_KEYS)[number];

export enum SubscriptionStatus {
  PendingProvisioning = 0,
  Trialing = 1,
  Active = 2,
  PastDue = 3,
  Unpaid = 4,
  Canceled = 5,
  Incomplete = 6,
  Paused = 7,
}

export enum AddonStatus {
  PendingActivation = 0,
  Active = 1,
  PendingRemoval = 2,
  Removed = 3,
}

export enum CouponKind {
  Lifetime = 0,
  Campaign = 1,
}

export enum DiscountStatus {
  Pending = 0,
  Active = 1,
  Ended = 2,
}

export interface SubscriptionAddon {
  code: string;
  status: AddonStatus;
  amountInCents: number;
  requestedAt: string;
  activatedAt: string | null;
  removedAt: string | null;
}

export interface SubscriptionDiscount {
  couponCode: string;
  kind: CouponKind;
  status: DiscountStatus;
  grantedAt: string;
  endedAt: string | null;
  percentOff: number | null;
  amountOffInCents: number | null;
}

export interface Subscription {
  planCode: string;
  planName: string;
  planAmountInCents: number;
  /** ISO 4217, as Stripe sends it (`brl`): upper-case it for the currency pipe. */
  currency: string;
  status: SubscriptionStatus;
  trialEndsAt: string | null;
  currentPeriodEndsAt: string | null;
  cancelAtPeriodEnd: boolean;
  /** A lifetime (founder) discount is in force. */
  isFounder: boolean;
  /** Plan plus add-ons in use, before discounts. */
  monthlyAmountInCents: number;
  /** After the discounts in force (estimate; the provider invoice is the reference). */
  discountedMonthlyAmountInCents: number;
  addons: SubscriptionAddon[];
  discounts: SubscriptionDiscount[];
}

export interface AddonCatalogItem {
  code: string;
  name: string;
  description: string;
  amountInCents: number;
  currency: string;
  isActive: boolean;
}

export interface PortalSession {
  url: string;
}

/** Embedded Stripe Checkout (setup mode). `publishableKey` null: the API runs the mock provider, nothing to mount. */
export interface PaymentMethodSession {
  clientSecret: string;
  publishableKey: string | null;
}

/** An open invoice's payment, confirmed in the app with Stripe's Payment Element. */
export interface InvoicePayment {
  invoiceId: string;
  /** Invoice number, for the dialog title. */
  number: string;
  clientSecret: string;
  /** Null: mock provider, no Stripe form to mount. */
  publishableKey: string | null;
  amountInCents: number;
  /** Lower case (`brl`). */
  currency: string;
}

export type InvoicePaymentResponse = Omit<InvoicePayment, 'invoiceId' | 'number'>;

/** A catalog add-on with where it stands on the store's subscription (null = not contracted). */
export interface AddonView {
  item: AddonCatalogItem;
  status: AddonStatus | null;
}

/** API error body: `{ code, message }`. */
export interface BillingApiError {
  code?: string;
  message?: string;
}

/** Add-ons and coupons can change only once the provider subscription exists and is alive. */
export const isChangeable = (status: SubscriptionStatus): boolean =>
  status === SubscriptionStatus.Trialing ||
  status === SubscriptionStatus.Active ||
  status === SubscriptionStatus.PastDue;
