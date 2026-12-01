import { Pipe, PipeTransform } from '@angular/core';
import {
  PaymentMethodType,
  paymentMethodTypeDescriptionKey,
} from '@app/shared/enum/payment-method-type.enum';

/**
 * Payment method enum → the translation key of its explanation, to chain with
 * `translate`: `[pTooltip]="method | paymentMethodTypeDescription | translate"`.
 */
@Pipe({
  name: 'paymentMethodTypeDescription',
})
export class PaymentMethodTypeDescriptionPipe implements PipeTransform {
  transform(type: PaymentMethodType | null | undefined): string {
    return paymentMethodTypeDescriptionKey(type);
  }
}
