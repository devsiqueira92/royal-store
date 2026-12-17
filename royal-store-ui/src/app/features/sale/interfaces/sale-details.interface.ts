import { PaymentMethodType } from '@app/shared/enum/payment-method-type.enum';
import {
  CardBrand,
  FeePeriod,
  FeeValueType,
  PaymentFeeType,
} from '@app/features/payment-method/interfaces/payment-method.interface';
import { SaleItemDetails } from './sale-item-details.interface';

/** A fee the store pays on the sale, as configured on the payment method when it was made. */
export interface SalePaymentFee {
  type: PaymentFeeType;
  valueType: FeeValueType;
  /** The configured percent or amount. */
  value: number;
  period: FeePeriod | null;
  description: string | null;
  /** What it took from this sale. */
  amount: number;
}

/** `scheduled`: guaranteed by the acquirer or bank, received on its date. `pending`: the customer still pays it. */
export type ReceivableStatus = 'scheduled' | 'pending' | 'received';

/** An installment received after the day of the sale (D+N). */
export interface SaleReceivable {
  installment: number;
  /** ISO date (YYYY-MM-DD). A pending one past it is overdue. */
  dueDate: string;
  amount: number;
  /** This installment's share of the fees. */
  feeAmount: number;
  netAmount: number;
  status: ReceivableStatus;
}

/** One line the sale was settled with. */
export interface SalePaymentDetails {
  /** The store's own name for the method. */
  name: string;
  paymentMethod: PaymentMethodType;
  /** Null when it is not a card. */
  brand: CardBrand | null;
  installments: number;
  amount: number;
  /** Empty when it was all received on the day of the sale. */
  receivables: SaleReceivable[];
}

export type SaleInvoiceStatus = 'Pending' | 'Processing' | 'Authorized' | 'Rejected';

/** The sale's NFC-e at the fiscal provider. */
export interface SaleInvoice {
  status: SaleInvoiceStatus;
  /** The 44-digit access key, once authorised. */
  accessKey: string | null;
  /** The provider's printable DANFE, once authorised. */
  danfeUrl: string | null;
  /** Why it is still pending or was rejected. */
  errorMessage: string | null;
}

export interface SaleDetails {
  id: string;
  subtotal: number;
  discountAmount: number;
  loyaltyDiscountApplied: number;
  paymentDiscountApplied: number;
  /** Payment fees charged to the customer, part of the total. */
  paymentSurcharge: number;
  taxAmount: number;
  totalAmount: number;
  cashbackApplied: number;
  /** Total less `paymentFees`; null on sales made before fees were recorded. */
  estimatedNetAmount: number | null;
  paymentFees: SalePaymentFee[];
  fulfillmentMode: string;
  sellerName: string | null;
  customerName: string | null;
  customerLoyaltyTierName: string | null;
  /** Several on a split payment. */
  payments: SalePaymentDetails[];
  soldAt: string;
  items: SaleItemDetails[];
  invoice: SaleInvoice;
}
