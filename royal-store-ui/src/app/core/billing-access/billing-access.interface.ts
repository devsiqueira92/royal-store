import { SubscriptionStatus } from '@app/features/profile/interfaces/subscription.interface';

/** `GET api/billing/access`. Enums travel as numbers. */
export enum SubscriptionAccess {
  Full = 0,
  /** Behind on payment, within the grace period: everything works, the store is warned. */
  Warning = 1,
  /** Past the grace period, or the subscription ended: reads only; writes answer 402. */
  ReadOnly = 2,
}

export interface BillingAccess {
  access: SubscriptionAccess;
  status: SubscriptionStatus | null;
  pastDueSince: string | null;
  readOnlyFrom: string | null;
  /** The caller may pay (the store's admin). */
  canManageBilling: boolean;
}

/** The API's answer to a write refused because the store is read-only. */
export const READ_ONLY_ERROR_CODE = 'subscription.read_only';
