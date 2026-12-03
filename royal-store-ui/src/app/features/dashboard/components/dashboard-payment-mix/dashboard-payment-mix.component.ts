import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { paymentMethodTypeKey } from '@app/shared/enum/payment-method-type.enum';
import { SkeletonModule } from 'primeng/skeleton';
import { FiscalPaymentType, PaymentMethodBreakdown } from '../../interfaces/sales-dashboard.interface';
import { Delta, deltaOf, OTHERS_COLOR, SERIES_SLOTS, seriesColor } from '../../utils/dashboard.util';

const ICONS: Partial<Record<FiscalPaymentType, string>> = {
  cash: 'pi pi-money-bill',
  creditCard: 'pi pi-credit-card',
  debitCard: 'pi pi-credit-card',
  storeCard: 'pi pi-credit-card',
  bankSlip: 'pi pi-barcode',
  pixDynamic: 'pi pi-qrcode',
  pixStatic: 'pi pi-qrcode',
  cashbackOrLoyalty: 'pi pi-star',
  giftCard: 'pi pi-gift',
  storeCredit: 'pi pi-wallet',
};

interface MixRow {
  readonly id: string;
  /** Translation key: the payment method's, or the folded "Others" row's. */
  readonly nameKey: string;
  readonly icon: string;
  readonly color: string;
  readonly amount: number;
  readonly share: number;
  readonly count: number;
  readonly delta: Delta;
}

/**
 * How customers paid: one stacked bar (2px surface gaps between shares) plus a list that names
 * every share with its amount, %, and change — so the split never relies on colour alone.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-dashboard-payment-mix',
  imports: [CurrencyPipe, DecimalPipe, TranslatePipe, SkeletonModule],
  templateUrl: './dashboard-payment-mix.component.html',
  styleUrl: './dashboard-payment-mix.component.scss',
})
export class DashboardPaymentMixComponent {
  readonly methods = input<readonly PaymentMethodBreakdown[] | null>(null);
  readonly compareLabel = input<string>('');

  protected readonly rows = computed<MixRow[]>(() => {
    const methods = (this.methods() ?? []).filter(m => m.amount > 0 || m.compareAmount > 0);
    // Fixed slots by position in the (amount-sorted) list; a 6th+ method folds into "Others".
    const visible = methods.length > SERIES_SLOTS ? methods.slice(0, SERIES_SLOTS - 1) : methods;
    const folded = methods.slice(visible.length);

    const rows: MixRow[] = visible.map((method, index) => ({
      id: method.paymentId,
      nameKey: paymentMethodTypeKey(method.paymentMethod),
      icon: ICONS[method.fiscalType] ?? 'pi pi-wallet',
      color: seriesColor(index),
      amount: method.amount,
      share: method.sharePercentage,
      count: method.count,
      delta: deltaOf(method.amount, method.compareAmount),
    }));

    if (folded.length) {
      const amount = folded.reduce((sum, m) => sum + m.amount, 0);
      rows.push({
        id: 'others',
        nameKey: 'dashboard.payments.others',
        icon: 'pi pi-ellipsis-h',
        color: OTHERS_COLOR,
        amount,
        share: folded.reduce((sum, m) => sum + m.sharePercentage, 0),
        count: folded.reduce((sum, m) => sum + m.count, 0),
        delta: deltaOf(amount, folded.reduce((sum, m) => sum + m.compareAmount, 0)),
      });
    }

    return rows;
  });

  protected readonly total = computed(() => this.rows().reduce((sum, r) => sum + r.amount, 0));
}
