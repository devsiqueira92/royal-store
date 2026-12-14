import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  output,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import type { StripeEmbeddedCheckout } from '@stripe/stripe-js';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { PaymentMethodSession } from '../../interfaces/subscription.interface';
import { stripeFor } from '../../utils/stripe-loader';

type MountState = 'loading' | 'ready' | 'failed' | 'mock';

/**
 * Card form dialog: Stripe's embedded Checkout (setup mode) mounted in the app. Card data is typed inside Stripe's
 * iframe only. Presentational over the session it is given: emits `completed` when Stripe reports the form done,
 * `closed` when dismissed. Only one embedded Checkout may exist at a time, so it is destroyed on close.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-payment-method-dialog',
  imports: [TranslatePipe, ButtonModule, DialogModule, MessageModule, ProgressSpinnerModule],
  templateUrl: './payment-method-dialog.component.html',
  styleUrl: './payment-method-dialog.component.scss',
})
export class PaymentMethodDialogComponent {
  readonly session = input<PaymentMethodSession | null>(null);

  readonly completed = output<void>();
  readonly closed = output<void>();

  private readonly container = viewChild<ElementRef<HTMLElement>>('checkout');
  private checkout: StripeEmbeddedCheckout | null = null;
  /** Ignores a mount that finishes after the dialog was closed or reopened with another session. */
  private mountId = 0;

  protected readonly state = signal<MountState>('loading');

  constructor() {
    effect(() => {
      const session = this.session();
      const container = this.container();
      untracked(() => {
        if (session && container) {
          void this.mount(session, container.nativeElement);
        } else if (!session) {
          this.unmount();
        }
      });
    });

    inject(DestroyRef).onDestroy(() => this.unmount());
  }

  protected onVisibleChange(visible: boolean): void {
    if (!visible) {
      this.unmount();
      this.closed.emit();
    }
  }

  private async mount(session: PaymentMethodSession, element: HTMLElement): Promise<void> {
    this.unmount();
    const id = ++this.mountId;

    if (!session.publishableKey) {
      this.state.set('mock');
      return;
    }

    this.state.set('loading');
    try {
      const stripe = await stripeFor(session.publishableKey);
      if (!stripe) {
        throw new Error('Stripe.js unavailable');
      }

      const checkout = await stripe.createEmbeddedCheckoutPage({
        fetchClientSecret: () => Promise.resolve(session.clientSecret),
        onComplete: () => {
          this.unmount();
          this.completed.emit();
        },
      });

      if (id !== this.mountId) {
        checkout.destroy();
        return;
      }

      this.checkout = checkout;
      checkout.mount(element);
      this.state.set('ready');
    } catch {
      if (id === this.mountId) {
        this.state.set('failed');
      }
    }
  }

  private unmount(): void {
    this.mountId++;
    this.checkout?.destroy();
    this.checkout = null;
  }
}
