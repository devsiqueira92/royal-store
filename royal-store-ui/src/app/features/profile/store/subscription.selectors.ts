import { createSelector } from '@ngrx/store';
import { AddonView } from '../interfaces/subscription.interface';
import { SubscriptionRequest, subscriptionFeature } from './subscription.reducer';

export const {
  selectSubscription,
  selectAddons,
  selectSubscriptionStatus,
  selectAddonsStatus,
  selectPaymentSession,
  selectInvoicePayment,
  selectPending,
  selectError,
} = subscriptionFeature;

/** True once both reads answered, successfully or not: the cards leave their skeleton. */
export const selectSubscriptionSettled = createSelector(
  selectSubscriptionStatus,
  selectAddonsStatus,
  (subscription, addons) =>
    (subscription === 'loaded' || subscription === 'error') && (addons === 'loaded' || addons === 'error'),
);

/** Every active catalog add-on, plus any the store still has that left the catalog. */
export const selectAddonViews = createSelector(selectAddons, selectSubscription, (catalog, subscription) => {
  const contracted = subscription?.addons ?? [];
  const views: AddonView[] = catalog.map(item => ({
    item,
    status: contracted.find(a => a.code === item.code)?.status ?? null,
  }));
  return views.filter(view => view.item.isActive || view.status !== null);
});

export const selectIsPending = (request: SubscriptionRequest) =>
  createSelector(selectPending, pending => pending.includes(request));

export const selectPendingAddonCodes = createSelector(selectPending, pending =>
  pending.filter(p => p.startsWith('addon:')).map(p => p.slice('addon:'.length)),
);
