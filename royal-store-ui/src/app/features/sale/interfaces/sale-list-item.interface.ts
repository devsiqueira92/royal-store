export interface SaleListItem {
  id: string;
  sellerName: string | null;
  subtotal: number;
  /** Manual, loyalty and payment method discounts. */
  discountAmount: number;
  totalAmount: number;
  /** What the store should receive after the payment fees; null on sales made before fees were recorded. */
  estimatedNetAmount: number | null;
  customerName: string | null;
  soldAt: string;
  fulfillmentMode: string;
}
