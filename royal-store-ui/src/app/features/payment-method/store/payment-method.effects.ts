import { inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { catchError, map, of, switchMap } from 'rxjs';
import { PaymentMethodService } from '../services/payment-method.service';
import { PaymentMethodActions } from './payment-method.actions';

const toError = (error: HttpErrorResponse): string =>
  error.error?.message ?? 'error.unknowError';

export const loadPaymentMethods = createEffect(
  (actions$ = inject(Actions), service = inject(PaymentMethodService)) => {
    return actions$.pipe(
      ofType(PaymentMethodActions.loadPaymentMethods),
      switchMap(() =>
        service.getAll().pipe(
          map(paymentMethods =>
            PaymentMethodActions.loadPaymentMethodsSuccess({ paymentMethods }),
          ),
          catchError(error =>
            of(
              PaymentMethodActions.loadPaymentMethodsFailure({
                error: toError(error),
              }),
            ),
          ),
        ),
      ),
    );
  },
  {
    functional: true,
  },
);

export const createPaymentMethod = createEffect(
  (actions$ = inject(Actions), service = inject(PaymentMethodService)) => {
    return actions$.pipe(
      ofType(PaymentMethodActions.createPaymentMethod),
      switchMap(({ request }) =>
        service.create(request).pipe(
          map(paymentMethod =>
            PaymentMethodActions.createPaymentMethodSuccess({ paymentMethod }),
          ),
          catchError((error: HttpErrorResponse) =>
            of(
              PaymentMethodActions.createPaymentMethodFailure({
                error: toError(error),
                code: error.error?.code ?? null,
              }),
            ),
          ),
        ),
      ),
    );
  },
  {
    functional: true,
  },
);

export const updatePaymentMethod = createEffect(
  (actions$ = inject(Actions), service = inject(PaymentMethodService)) => {
    return actions$.pipe(
      ofType(PaymentMethodActions.updatePaymentMethod),
      switchMap(({ id, request }) =>
        service.update(id, request).pipe(
          map(paymentMethod =>
            PaymentMethodActions.updatePaymentMethodSuccess({ paymentMethod }),
          ),
          catchError((error: HttpErrorResponse) =>
            of(
              PaymentMethodActions.updatePaymentMethodFailure({
                error: toError(error),
                code: error.error?.code ?? null,
              }),
            ),
          ),
        ),
      ),
    );
  },
  {
    functional: true,
  },
);

export const activatePaymentMethod = createEffect(
  (actions$ = inject(Actions), service = inject(PaymentMethodService)) => {
    return actions$.pipe(
      ofType(PaymentMethodActions.activatePaymentMethod),
      switchMap(({ id }) =>
        service.activate(id).pipe(
          map(paymentMethod =>
            PaymentMethodActions.activatePaymentMethodSuccess({
              paymentMethod,
            }),
          ),
          catchError(error =>
            of(
              PaymentMethodActions.activatePaymentMethodFailure({
                error: toError(error),
              }),
            ),
          ),
        ),
      ),
    );
  },
  {
    functional: true,
  },
);

export const deactivatePaymentMethod = createEffect(
  (actions$ = inject(Actions), service = inject(PaymentMethodService)) => {
    return actions$.pipe(
      ofType(PaymentMethodActions.deactivatePaymentMethod),
      switchMap(({ id }) =>
        service.deactivate(id).pipe(
          map(paymentMethod =>
            PaymentMethodActions.deactivatePaymentMethodSuccess({
              paymentMethod,
            }),
          ),
          catchError(error =>
            of(
              PaymentMethodActions.deactivatePaymentMethodFailure({
                error: toError(error),
              }),
            ),
          ),
        ),
      ),
    );
  },
  {
    functional: true,
  },
);
