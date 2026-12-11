import { CurrencyPipe, DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  input,
  output,
} from '@angular/core';
import { ButtonModule } from 'primeng/button';
import { TranslatePipe } from '@ngx-translate/core';
import { PaymentMethodTypePipe } from '@app/shared/pipes/payment-method-type.pipe';
import { PaymentMethodType } from '@app/shared/enum/payment-method-type.enum';
import {
  CashMovementResponse,
  RecordedCashMovementType,
} from '../../interfaces/cash-movement-response.interface';

const OUTGOING_TYPES: RecordedCashMovementType[] = ['withdrawal'];

const MOVEMENT_ICONS: Record<RecordedCashMovementType, string> = {
  sale: 'pi-shopping-cart',
  supplement: 'pi-plus',
  withdrawal: 'pi-minus',
};

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-cash-movement-list',
  imports: [ButtonModule, CurrencyPipe, DatePipe, TranslatePipe, PaymentMethodTypePipe],
  templateUrl: './cash-movement-list.component.html',
  styleUrl: './cash-movement-list.component.scss',
})
export class CashMovementListComponent {
  readonly movements = input.required<CashMovementResponse[]>();
  /** Older movements remain on the server (the list is paged, newest first). */
  readonly hasMore = input(false);
  readonly isLoadingMore = input(false);
  readonly loadMore = output<void>();

  protected isOutgoing(type: RecordedCashMovementType): boolean {
    return OUTGOING_TYPES.includes(type);
  }

  /** A sale is titled by how it was paid: "Venda em dinheiro", "Venda no Pix"... */
  protected titleKey(movement: CashMovementResponse): string {
    if (movement.type !== 'sale') {
      return `cashShift.movements.type.${movement.type}`;
    }

    const methods = movement.paymentMethods ?? [];
    if (methods.length > 1) {
      return 'cashShift.movements.saleType.Mixed';
    }
    const name = methods.length === 1 ? PaymentMethodType[methods[0]] : undefined;
    return `cashShift.movements.saleType.${name ?? 'Unknown'}`;
  }

  /** A sale's description is "#<sale guid>"; only its last 5 characters are shown. */
  protected descriptionOf(movement: CashMovementResponse): string {
    const description = movement.description ?? '';
    if (movement.type !== 'sale') {
      return description;
    }
    const reference = description.replace(/^#/, '');
    return reference ? `#${reference.slice(-5)}` : '';
  }

  /** Card, Pix and other non-cash sales never reach the drawer, so they do not count at closing. */
  protected touchesDrawer(movement: CashMovementResponse): boolean {
    if (movement.type !== 'sale') {
      return true;
    }
    const methods = movement.paymentMethods ?? [];
    return methods.length === 0 || methods.includes(PaymentMethodType.Cash);
  }

  protected iconFor(type: RecordedCashMovementType): string {
    return MOVEMENT_ICONS[type];
  }
}
