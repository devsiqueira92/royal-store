import {
  loadPaymentMethods,
  createPaymentMethod,
  updatePaymentMethod,
  activatePaymentMethod,
  deactivatePaymentMethod,
} from './payment-method.effects';

export const paymentMethodStore = {
  loadPaymentMethods,
  createPaymentMethod,
  updatePaymentMethod,
  activatePaymentMethod,
  deactivatePaymentMethod,
};
