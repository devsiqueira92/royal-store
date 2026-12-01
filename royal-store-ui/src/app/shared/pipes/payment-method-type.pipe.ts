import { Pipe, PipeTransform } from '@angular/core';
import {
  PaymentMethodType,
  paymentMethodTypeKey,
} from '@app/shared/enum/payment-method-type.enum';

/**
 * Payment method enum → its translation key, to chain with `translate` so the
 * text follows the user's language: `{{ method | paymentMethodType | translate }}`.
 */
@Pipe({
  name: 'paymentMethodType',
})
export class PaymentMethodTypePipe implements PipeTransform {
  transform(type: PaymentMethodType | null | undefined): string {
    return paymentMethodTypeKey(type);
  }
}
