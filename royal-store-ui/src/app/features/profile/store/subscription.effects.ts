import { inject } from '@angular/core';
import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { DOCUMENT } from '@angular/common';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { TranslateService } from '@ngx-translate/core';
import { catchError, delay, exhaustMap, map, mergeMap, of, switchMap, tap } from 'rxjs';
import { NotificationService } from '@app/shared/services/notification.service';
import { BillingApiError } from '../interfaces/subscription.interface';
import { SubscriptionService } from '../services/subscription.service';
import { AccountActions } from './account.actions';
import { SubscriptionActions } from './subscription.actions';

const UNKNOWN_ERROR = 'unknown';

const toErrorCode = (error: HttpErrorResponse): string =>
  (error.error as BillingApiError | null)?.code ?? UNKNOWN_ERROR;

/* ---------- Reads ---------- */

/** 404 = the store has no subscription yet: not an error, the tab shows an empty state. */
export const loadSubscription = createEffect(
  (actions$ = inject(Actions), service = inject(SubscriptionService)) =>
    actions$.pipe(
      ofType(SubscriptionActions.loadSubscription),
      switchMap(() =>
        service.getSubscription().pipe(
          map(subscription => SubscriptionActions.loadSubscriptionSuccess({ subscription })),
          catchError((error: HttpErrorResponse) =>
            of(
              error.status === HttpStatusCode.NotFound
                ? SubscriptionActions.loadSubscriptionSuccess({ subscription: null })
                : SubscriptionActions.loadSubscriptionFailure({ error: toErrorCode(error) }),
            ),
          ),
        ),
      ),
    ),
  { functional: true },
);

export const loadAddons = createEffect(
  (actions$ = inject(Actions), service = inject(SubscriptionService)) =>
    actions$.pipe(
      ofType(SubscriptionActions.loadAddons),
      switchMap(() =>
        service.getAvailableAddons().pipe(
          map(addons => SubscriptionActions.loadAddonsSuccess({ addons })),
          catchError((error: HttpErrorResponse) =>
            of(SubscriptionActions.loadAddonsFailure({ error: toErrorCode(error) })),
          ),
        ),
      ),
    ),
  { functional: true },
);

/* ---------- Add-ons ---------- */

/** One request per add-on at a time (the component disables its buttons); different add-ons run in parallel. */
export const addAddon = createEffect(
  (actions$ = inject(Actions), service = inject(SubscriptionService)) =>
    actions$.pipe(
      ofType(SubscriptionActions.addAddon),
      mergeMap(({ addonCode }) =>
        service.addAddon(addonCode).pipe(
          map(addon => SubscriptionActions.addAddonSuccess({ addon })),
          catchError((error: HttpErrorResponse) =>
            of(SubscriptionActions.addAddonFailure({ addonCode, error: toErrorCode(error) })),
          ),
        ),
      ),
    ),
  { functional: true },
);

export const removeAddon = createEffect(
  (actions$ = inject(Actions), service = inject(SubscriptionService)) =>
    actions$.pipe(
      ofType(SubscriptionActions.removeAddon),
      mergeMap(({ addonCode }) =>
        service.removeAddon(addonCode).pipe(
          map(addon => SubscriptionActions.removeAddonSuccess({ addon })),
          catchError((error: HttpErrorResponse) =>
            of(SubscriptionActions.removeAddonFailure({ addonCode, error: toErrorCode(error) })),
          ),
        ),
      ),
    ),
  { functional: true },
);

/* ---------- Coupons ---------- */

export const redeemCoupon = createEffect(
  (actions$ = inject(Actions), service = inject(SubscriptionService)) =>
    actions$.pipe(
      ofType(SubscriptionActions.redeemCoupon),
      exhaustMap(({ code }) =>
        service.redeemCoupon(code).pipe(
          map(discount => SubscriptionActions.redeemCouponSuccess({ discount })),
          catchError((error: HttpErrorResponse) =>
            of(SubscriptionActions.redeemCouponFailure({ error: toErrorCode(error) })),
          ),
        ),
      ),
    ),
  { functional: true },
);

/* ---------- Customer Portal ---------- */

export const openPortal = createEffect(
  (actions$ = inject(Actions), service = inject(SubscriptionService)) =>
    actions$.pipe(
      ofType(SubscriptionActions.openPortal),
      exhaustMap(() =>
        service.createPortalSession().pipe(
          map(({ url }) => SubscriptionActions.openPortalSuccess({ url })),
          catchError((error: HttpErrorResponse) =>
            of(SubscriptionActions.openPortalFailure({ error: toErrorCode(error) })),
          ),
        ),
      ),
    ),
  { functional: true },
);

/** Embedded Checkout (setup mode): the session is mounted in a dialog; the card is saved by the webhook. */
export const openPaymentMethod = createEffect(
  (actions$ = inject(Actions), service = inject(SubscriptionService)) =>
    actions$.pipe(
      ofType(SubscriptionActions.openPaymentMethod),
      exhaustMap(() =>
        service.createPaymentMethodSession().pipe(
          map(session => SubscriptionActions.openPaymentMethodSuccess({ session })),
          catchError((error: HttpErrorResponse) =>
            of(SubscriptionActions.openPaymentMethodFailure({ error: toErrorCode(error) })),
          ),
        ),
      ),
    ),
  { functional: true },
);

/**
 * The form is done, but the card is applied by the `checkout.session.completed` webhook (and pays the open
 * invoice): say it is being confirmed, then re-read the subscription once the webhook has had time to land.
 */
export const confirmPaymentMethod = createEffect(
  (
    actions$ = inject(Actions),
    notification = inject(NotificationService),
    translate = inject(TranslateService),
  ) =>
    actions$.pipe(
      ofType(SubscriptionActions.paymentMethodCompleted),
      tap(() =>
        notification.success({
          summary: translate.instant('account.toasts.paymentMethodSaved.summary'),
          detail: translate.instant('account.toasts.paymentMethodSaved.detail'),
        }),
      ),
      delay(4000),
      map(() => SubscriptionActions.loadSubscription()),
    ),
  { functional: true },
);

/* ---------- Invoices ---------- */

/** The open invoice's payment, mounted in a dialog (Payment Element). */
export const openInvoicePayment = createEffect(
  (actions$ = inject(Actions), service = inject(SubscriptionService)) =>
    actions$.pipe(
      ofType(SubscriptionActions.openInvoicePayment),
      exhaustMap(({ invoiceId, number }) =>
        service.createInvoicePayment(invoiceId).pipe(
          map(payment => SubscriptionActions.openInvoicePaymentSuccess({ payment: { ...payment, invoiceId, number } })),
          catchError((error: HttpErrorResponse) =>
            of(SubscriptionActions.openInvoicePaymentFailure({ invoiceId, error: toErrorCode(error) })),
          ),
        ),
      ),
    ),
  { functional: true },
);

/**
 * Stripe took the payment; the invoice is marked paid by the `invoice.paid` webhook: say so, then re-read the
 * invoices and the subscription (a past-due store turns active) once the webhook has had time to land.
 */
export const confirmInvoicePayment = createEffect(
  (
    actions$ = inject(Actions),
    notification = inject(NotificationService),
    translate = inject(TranslateService),
  ) =>
    actions$.pipe(
      ofType(SubscriptionActions.invoicePaymentCompleted),
      tap(() =>
        notification.success({
          summary: translate.instant('account.subscription.toasts.invoicePaid.summary'),
          detail: translate.instant('account.subscription.toasts.invoicePaid.detail'),
        }),
      ),
      delay(4000),
      mergeMap(() => [AccountActions.loadInvoices(), SubscriptionActions.loadSubscription()]),
    ),
  { functional: true },
);

/* ---------- Cancellation ---------- */

export const cancelSubscription = createEffect(
  (actions$ = inject(Actions), service = inject(SubscriptionService)) =>
    actions$.pipe(
      ofType(SubscriptionActions.cancelSubscription),
      exhaustMap(() =>
        service.cancelSubscription().pipe(
          map(() => SubscriptionActions.cancelSubscriptionSuccess()),
          catchError((error: HttpErrorResponse) =>
            of(SubscriptionActions.cancelSubscriptionFailure({ error: toErrorCode(error) })),
          ),
        ),
      ),
    ),
  { functional: true },
);

export const resumeSubscription = createEffect(
  (actions$ = inject(Actions), service = inject(SubscriptionService)) =>
    actions$.pipe(
      ofType(SubscriptionActions.resumeSubscription),
      exhaustMap(() =>
        service.resumeSubscription().pipe(
          map(() => SubscriptionActions.resumeSubscriptionSuccess()),
          catchError((error: HttpErrorResponse) =>
            of(SubscriptionActions.resumeSubscriptionFailure({ error: toErrorCode(error) })),
          ),
        ),
      ),
    ),
  { functional: true },
);

/**
 * The portal opens in a new tab, so the app stays where it was. A blocked pop-up (no tab returned) falls back to
 * the same tab; the portal returns to `Billing:PortalReturnUrl`.
 */
export const redirectToPortal = createEffect(
  (actions$ = inject(Actions), document = inject(DOCUMENT)) =>
    actions$.pipe(
      ofType(SubscriptionActions.openPortalSuccess),
      tap(({ url }) => {
        const tab = document.defaultView?.open(url, '_blank');
        if (tab) {
          tab.opener = null;
        } else {
          document.location.assign(url);
        }
      }),
    ),
  { functional: true, dispatch: false },
);

/* ---------- Toasts ---------- */

const SUCCESS_TOAST: Record<string, string> = {
  [SubscriptionActions.addAddonSuccess.type]: 'addonRequested',
  [SubscriptionActions.removeAddonSuccess.type]: 'addonRemovalRequested',
  [SubscriptionActions.redeemCouponSuccess.type]: 'couponRedeemed',
  [SubscriptionActions.cancelSubscriptionSuccess.type]: 'subscriptionCanceled',
  [SubscriptionActions.resumeSubscriptionSuccess.type]: 'subscriptionResumed',
};

export const notifySubscriptionSuccess = createEffect(
  (
    actions$ = inject(Actions),
    notification = inject(NotificationService),
    translate = inject(TranslateService),
  ) =>
    actions$.pipe(
      ofType(
        SubscriptionActions.addAddonSuccess,
        SubscriptionActions.removeAddonSuccess,
        SubscriptionActions.redeemCouponSuccess,
        SubscriptionActions.cancelSubscriptionSuccess,
        SubscriptionActions.resumeSubscriptionSuccess,
      ),
      tap(action => {
        const key = SUCCESS_TOAST[action.type];
        notification.success({
          summary: translate.instant(`account.subscription.toasts.${key}.summary`),
          detail: translate.instant(`account.subscription.toasts.${key}.detail`),
        });
      }),
    ),
  { functional: true, dispatch: false },
);

/** Mutations only: a failed read shows its own state in the card. API codes (`coupon.expired`) map to `coupon_expired` keys. */
export const notifySubscriptionFailure = createEffect(
  (
    actions$ = inject(Actions),
    notification = inject(NotificationService),
    translate = inject(TranslateService),
  ) =>
    actions$.pipe(
      ofType(
        SubscriptionActions.addAddonFailure,
        SubscriptionActions.removeAddonFailure,
        SubscriptionActions.redeemCouponFailure,
        SubscriptionActions.openPortalFailure,
        SubscriptionActions.openPaymentMethodFailure,
        SubscriptionActions.openInvoicePaymentFailure,
        SubscriptionActions.cancelSubscriptionFailure,
        SubscriptionActions.resumeSubscriptionFailure,
      ),
      tap(({ error }) => {
        const key = `account.subscription.errors.${error.replaceAll('.', '_')}`;
        const detail = translate.instant(key);
        notification.error({
          summary: translate.instant('account.toasts.error.summary'),
          detail: detail === key ? translate.instant(`account.subscription.errors.${UNKNOWN_ERROR}`) : detail,
        });
      }),
    ),
  { functional: true, dispatch: false },
);
