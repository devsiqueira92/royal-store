import { FormControl, FormGroup } from '@angular/forms';
import { CardBrand } from '@app/features/payment-method/interfaces/payment-method.interface';
import { FeeTerms } from '@app/features/payment-method/utils/payment-fees.util';

/** Card methods, which ask for a brand. */
export type CardPaymentType = 'credit' | 'debit' | 'store';

/** Brand and installments of a payment line. A method split without a card, such as a bank slip, has neither brand nor type. */
export interface CardPaymentDetails {
  flag: CardBrand | null;
  type: CardPaymentType | null;
  installments: number;
}

export interface PaymentDetails {
  /** A real payment-method catalog id — never a fixed enum. */
  methodId: string | null;
  /** The selected method's catalog fiscal payment code. */
  fiscalType: number;
  /** The selected method's catalog discount as a 0..1 rate. */
  discountRate: number;
  /** Fees the customer pays on top, for the chosen brand and installments. */
  passedFees: FeeTerms;
  card: CardPaymentDetails | null;
  /** Cash handed over by the customer, to work out the change; null when not typed or not cash. */
  cashReceived: number | null;
}

export interface PaymentState {
  valid: boolean;
  details: PaymentDetails;
}

/** One line of the final charge payload — the chosen method, plus a separate line per cashback
 * redemption applied on top of it. */
export interface PaymentEntry {
  methodId: string;
  fiscalType: number;
  amount: number;
  discountRate: number;
  card: CardPaymentDetails | null;
}

export type CardPaymentForm = FormGroup<{
  flag: FormControl<CardBrand | null>;
  installments: FormControl<number>;
}>;

export type PaymentForm = FormGroup<{
  method: FormControl<string | null>;
  card: CardPaymentForm;
  cashReceived: FormControl<number | null>;
}>;
