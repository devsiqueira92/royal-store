import { inject, Injectable } from '@angular/core';
import { Actions, ofType } from '@ngrx/effects';
import { Store } from '@ngrx/store';
import { map } from 'rxjs';
import { SavePaymentMethodRequest } from '../interfaces/payment-method.interface';
import { PaymentMethodActions } from '../store/payment-method.actions';
import {
  selectPaymentMethods,
  selectSelectedPaymentMethod,
  selectActivePaymentMethods,
  selectIsLoading,
  selectError,
} from '../store/payment-method.selectors';

@Injectable({
  providedIn: 'root',
})
export class PaymentMethodFacade {
  private store = inject(Store);
  private readonly actions$ = inject(Actions);

  paymentMethods$ = this.store.select(selectPaymentMethods);
  activePaymentMethods$ = this.store.select(selectActivePaymentMethods);
  selectedPaymentMethod$ = this.store.select(selectSelectedPaymentMethod);
  isLoading$ = this.store.select(selectIsLoading);
  error$ = this.store.select(selectError);

  /** Emits once a create or an update has succeeded on the API. */
  saved$ = this.actions$.pipe(
    ofType(
      PaymentMethodActions.createPaymentMethodSuccess,
      PaymentMethodActions.updatePaymentMethodSuccess,
    ),
    map(({ paymentMethod }) => paymentMethod),
  );

  /** The API's error code when a create or an update is refused; null when it sent none. */
  saveFailed$ = this.actions$.pipe(
    ofType(
      PaymentMethodActions.createPaymentMethodFailure,
      PaymentMethodActions.updatePaymentMethodFailure,
    ),
    map(({ code }) => code),
  );

  loadPaymentMethods(): void {
    this.store.dispatch(PaymentMethodActions.loadPaymentMethods());
  }

  selectPaymentMethod(id: string): void {
    this.store.dispatch(PaymentMethodActions.selectPaymentMethod({ id }));
  }

  clearSelectedPaymentMethod(): void {
    this.store.dispatch(PaymentMethodActions.clearSelectedPaymentMethod());
  }

  create(request: SavePaymentMethodRequest): void {
    this.store.dispatch(PaymentMethodActions.createPaymentMethod({ request }));
  }

  update(id: string, request: SavePaymentMethodRequest): void {
    this.store.dispatch(
      PaymentMethodActions.updatePaymentMethod({ id, request }),
    );
  }

  activate(id: string): void {
    this.store.dispatch(PaymentMethodActions.activatePaymentMethod({ id }));
  }

  deactivate(id: string): void {
    this.store.dispatch(PaymentMethodActions.deactivatePaymentMethod({ id }));
  }
}
