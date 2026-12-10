import { ChangeDetectionStrategy, Component, effect, input, output, untracked } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TagModule } from 'primeng/tag';
import {
  COUPON_KIND_KEYS,
  DISCOUNT_STATUS_KEYS,
  DiscountStatusKey,
  SubscriptionDiscount,
} from '../../interfaces/subscription.interface';

type TagSeverity = 'success' | 'secondary' | 'info';

const DISCOUNT_SEVERITY: Record<DiscountStatusKey, TagSeverity> = {
  pending: 'info',
  active: 'success',
  ended: 'secondary',
};

/** Discounts on the subscription and the campaign-code field. Presentational. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-subscription-coupon',
  imports: [DatePipe, ReactiveFormsModule, TranslatePipe, ButtonModule, InputTextModule, TagModule],
  templateUrl: './subscription-coupon.component.html',
  styleUrl: './subscription-coupon.component.scss',
})
export class SubscriptionCouponComponent {
  readonly discounts = input.required<SubscriptionDiscount[]>();
  readonly pending = input<boolean>(false);
  readonly changeable = input<boolean>(false);

  readonly redeem = output<string>();

  protected readonly code = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, Validators.maxLength(40)],
  });

  /** Binds the `<form>` so Angular handles submit (otherwise the browser posts and reloads the page). */
  protected readonly form = new FormGroup({ code: this.code });

  protected readonly kindKeys = COUPON_KIND_KEYS;
  protected readonly statusKeys = DISCOUNT_STATUS_KEYS;
  protected readonly severity = DISCOUNT_SEVERITY;

  constructor() {
    // A redeemed code shows up in the list: clear the field once it does.
    effect(() => {
      const codes = this.discounts().map(d => d.couponCode);
      untracked(() => {
        if (codes.includes(this.normalized())) {
          this.code.reset();
        }
      });
    });
  }

  protected onSubmit(): void {
    const code = this.normalized();
    if (!code || this.pending() || !this.changeable()) {
      this.code.markAsTouched();
      return;
    }
    this.redeem.emit(code);
  }

  private normalized(): string {
    return this.code.value.trim().toUpperCase();
  }
}
