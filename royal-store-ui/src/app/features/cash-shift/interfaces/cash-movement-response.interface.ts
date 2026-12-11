import { PaymentMethodType } from '@app/shared/enum/payment-method-type.enum';

export type RecordedCashMovementType = 'sale' | 'supplement' | 'withdrawal';

export interface CashMovementResponse {
  id: string;
  cashShiftId: string;
  type: RecordedCashMovementType;
  amount: number;
  description: string | null;
  /** How a sale movement was paid; empty for supplements and withdrawals. */
  paymentMethods?: PaymentMethodType[];
  userId: string | null;
  movedAt: string;
}
