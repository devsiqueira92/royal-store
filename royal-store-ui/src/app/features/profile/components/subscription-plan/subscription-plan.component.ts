import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { MessageModule } from 'primeng/message';
import { TagModule } from 'primeng/tag';
import {
  CouponKind,
  DiscountStatus,
  isChangeable,
  Subscription,
  SUBSCRIPTION_STATUS_KEYS,
  SubscriptionStatus,
  SubscriptionStatusKey,
} from '../../interfaces/subscription.interface';

type TagSeverity = 'success' | 'warn' | 'danger' | 'secondary' | 'info';

const STATUS_SEVERITY: Record<SubscriptionStatusKey, TagSeverity> = {
  pendingProvisioning: 'secondary',
  trialing: 'info',
  active: 'success',
  pastDue: 'danger',
  unpaid: 'danger',
  canceled: 'secondary',
  incomplete: 'warn',
  paused: 'warn',
};

/** Current plan strip: identity | price and dates | portal action. Presentational. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-subscription-plan',
  imports: [CurrencyPipe, DatePipe, TranslatePipe, ButtonModule, MessageModule, TagModule],
  templateUrl: './subscription-plan.component.html',
  styleUrl: './subscription-plan.component.scss',
})
export class SubscriptionPlanComponent {
  readonly subscription = input.required<Subscription>();
  readonly portalPending = input<boolean>(false);
  readonly paymentMethodPending = input<boolean>(false);
  readonly cancelPending = input<boolean>(false);
  readonly resumePending = input<boolean>(false);

  readonly managePortal = output<void>();
  readonly addPaymentMethod = output<void>();
  readonly cancelSubscription = output<void>();
  readonly resumeSubscription = output<void>();

  protected readonly statusKey = computed(() => SUBSCRIPTION_STATUS_KEYS[this.subscription().status]);
  protected readonly severity = computed(() => STATUS_SEVERITY[this.statusKey()]);
  protected readonly currency = computed(() => this.subscription().currency.toUpperCase());
  protected readonly amount = computed(() => this.subscription().discountedMonthlyAmountInCents / 100);
  /** Full price, shown struck through when a discount lowers it. */
  protected readonly fullAmount = computed(() => {
    const sub = this.subscription();
    return sub.discountedMonthlyAmountInCents < sub.monthlyAmountInCents ? sub.monthlyAmountInCents / 100 : null;
  });
  protected readonly founderPercent = computed(() => {
    const sub = this.subscription();
    return sub.isFounder
      ? (sub.discounts.find(d => d.kind === CouponKind.Lifetime && d.status !== DiscountStatus.Ended)?.percentOff ?? null)
      : null;
  });
  protected readonly isTrialing = computed(() => this.subscription().status === SubscriptionStatus.Trialing);
  protected readonly isProvisioning = computed(
    () => this.subscription().status === SubscriptionStatus.PendingProvisioning,
  );
  protected readonly changeable = computed(() => isChangeable(this.subscription().status));
  /** Trial or unpaid: the card is the main action ("Adicionar cartão"); otherwise it is a change ("Alterar cartão"). */
  protected readonly canAddPaymentMethod = computed(() => this.isTrialing() || this.needsPayment());
  protected readonly canCancel = computed(() => this.changeable() && !this.subscription().cancelAtPeriodEnd);
  protected readonly canResume = computed(() => this.changeable() && this.subscription().cancelAtPeriodEnd);
  protected readonly needsPayment = computed(() =>
    [SubscriptionStatus.PastDue, SubscriptionStatus.Unpaid, SubscriptionStatus.Incomplete].includes(
      this.subscription().status,
    ),
  );
}
