import { PaymentMethodType } from '@app/shared/enum/payment-method-type.enum';
import {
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

export interface SaleDetails {
  id: string;
  subtotal: number;
  discountAmount: number;
  loyaltyDiscountApplied: number;
  paymentDiscountApplied: number;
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
  /** Methods the sale was paid with; several on a split payment. */
  paymentMethods: PaymentMethodType[];
  soldAt: string;
  items: SaleItemDetails[];
}
