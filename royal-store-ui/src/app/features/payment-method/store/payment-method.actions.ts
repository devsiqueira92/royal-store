import { createActionGroup, emptyProps, props } from '@ngrx/store';
import {
  PaymentMethod,
  SavePaymentMethodRequest,
} from '../interfaces/payment-method.interface';

export const PaymentMethodActions = createActionGroup({
  source: 'PaymentMethod',
  events: {
    'Load Payment Methods': emptyProps(),
    'Load Payment Methods Success': props<{
      paymentMethods: PaymentMethod[];
    }>(),
    'Load Payment Methods Failure': props<{ error: string }>(),
    'Select Payment Method': props<{ id: string }>(),
    'Clear Selected Payment Method': emptyProps(),
    'Create Payment Method': props<{ request: SavePaymentMethodRequest }>(),
    'Create Payment Method Success': props<{
      paymentMethod: PaymentMethod;
    }>(),
    /** `code` is the API's error code, for the form to point at the field. */
    'Create Payment Method Failure': props<{
      error: string;
      code: string | null;
    }>(),
    'Update Payment Method': props<{
      id: string;
      request: SavePaymentMethodRequest;
    }>(),
    'Update Payment Method Success': props<{
      paymentMethod: PaymentMethod;
    }>(),
    'Update Payment Method Failure': props<{
      error: string;
      code: string | null;
    }>(),
    'Activate Payment Method': props<{ id: string }>(),
    'Activate Payment Method Success': props<{
      paymentMethod: PaymentMethod;
    }>(),
    'Activate Payment Method Failure': props<{ error: string }>(),
    'Deactivate Payment Method': props<{ id: string }>(),
    'Deactivate Payment Method Success': props<{
      paymentMethod: PaymentMethod;
    }>(),
    'Deactivate Payment Method Failure': props<{ error: string }>(),
  },
});
