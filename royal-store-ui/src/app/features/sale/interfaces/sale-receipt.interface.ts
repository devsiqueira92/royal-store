import { ReceiptItem } from './receipt-item.interface';
import { ReceiptPayment } from './receipt-payment.interface';

export interface SaleReceipt {
  receiptCode: string;
  soldAt: string;
  customerName: string | null;
  storeName: string | null;
  subtotal: number;
  discountAmount: number;
  /** Payment fees charged to the customer, part of the total. */
  paymentSurcharge: number;
  taxAmount: number;
  totalAmount: number;
  items: ReceiptItem[];
  payments: ReceiptPayment[];
}
