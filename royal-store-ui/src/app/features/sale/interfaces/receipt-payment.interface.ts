import { PaymentMethodType } from '@app/shared/enum/payment-method-type.enum';

export interface ReceiptPayment {
  /** Translated when shown/printed, in the user's language. Null if the API couldn't resolve it. */
  paymentMethod: PaymentMethodType | null;
  amount: number;
}
