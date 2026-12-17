import { FormControl } from '@angular/forms';
import { PaymentMethodType } from '@app/shared/enum/payment-method-type.enum';

export type CardBrand =
  | 'visa'
  | 'mastercard'
  | 'elo'
  | 'amex'
  | 'hipercard'
  | 'diners'
  | 'aura'
  | 'cabal'
  | 'other';

export type PaymentFeeType =
  | 'bank'
  | 'acquirer'
  | 'transaction'
  | 'anticipation'
  | 'issuance'
  | 'lateFine'
  | 'lateInterest'
  | 'other';

export type FeeValueType = 'percentage' | 'fixed';
export type FeePeriod = 'daily' | 'monthly';

/** One fee for one scenario ("Mastercard, 2x, 2.5%"). */
export interface PaymentFee {
  type: PaymentFeeType;
  valueType: FeeValueType;
  /** Percent or amount, see `valueType`. A fixed amount covers the whole payment. */
  value: number;
  /** Null applies to every brand without a fee of its own for the same type and installments. */
  brand: CardBrand | null;
  /** Exact installment count; null applies to every count. */
  installments: number | null;
  /** Required for late interest, optional for anticipation, null for the rest. */
  period: FeePeriod | null;
  description: string | null;
}

/**
 * When the money reaches the store: the first installment `settlementDays` after the sale (D+N), each next
 * one `settlementIntervalDays` later; an interval of 0 receives them all on the same day (anticipated).
 */
export interface SettlementTerms {
  settlementDays: number;
  settlementIntervalDays: number;
}

/** A fee while it is typed: the value may still be empty. */
export type PaymentFeeDraft = Omit<PaymentFee, 'value'> & { value: number | null };

export interface PaymentMethod extends SettlementTerms {
  id: string;
  /** The store's own name, unique ignoring case. */
  name: string;
  /** Translate with the `paymentMethodType` pipe. */
  paymentMethod: PaymentMethodType;
  /** Fiscal code of `paymentMethod` ("03"). */
  paymentType: string;
  maxInstallments: number;
  /** Empty accepts any brand. Only card methods have them. */
  acceptedBrands: CardBrand[];
  fees: PaymentFee[];
  /** The customer pays the fees: they are added to the sale's total at the checkout. */
  passFeesToCustomer: boolean;
  discount: number;
  active: boolean;
}

/** Body of both create and update; brands and fees are the complete sets. */
export interface SavePaymentMethodRequest extends SettlementTerms {
  name: string;
  paymentType: string;
  maxInstallments: number;
  acceptedBrands: CardBrand[];
  fees: PaymentFee[];
  passFeesToCustomer: boolean;
  discount: number;
}

export interface PaymentMethodFormControls {
  name: FormControl<string>;
  paymentType: FormControl<string | null>;
  maxInstallments: FormControl<number | null>;
  discount: FormControl<number | null>;
  passFeesToCustomer: FormControl<boolean>;
  settlementDays: FormControl<number | null>;
  settlementIntervalDays: FormControl<number | null>;
}
