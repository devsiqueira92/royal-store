import { FormControl } from '@angular/forms';
import { PaymentMethodType } from '@app/shared/enum/payment-method-type.enum';

export interface PaymentMethod {
  id: string;
  /** Translate with the `paymentMethodType` pipe. */
  paymentMethod: PaymentMethodType;
  paymentType: string;
  discount: number;
  active: boolean;
}

export interface PaymentMethodFormControls {
  discount: FormControl<number | null>;
}
