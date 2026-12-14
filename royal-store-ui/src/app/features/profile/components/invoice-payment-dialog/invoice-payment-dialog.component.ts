import {
  ChangeDetectionStrategy,
  Component,
  computed,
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
import { CurrencyPipe, DOCUMENT } from '@angular/common';
import { TranslatePipe } from '@ngx-translate/core';
import type { Stripe, StripeElements, StripePaymentElement } from '@stripe/stripe-js';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { InvoicePayment } from '../../interfaces/subscription.interface';
import { stripeFor } from '../../utils/stripe-loader';

type PaymentState = 'loading' | 'ready' | 'paying' | 'failed' | 'mock';

/**
 * Pays an open invoice in the app: Stripe's Payment Element over the invoice's own payment (card, 3DS in Stripe's
 * frame). Presentational over the payment it is given: emits `completed` once Stripe confirms the payment,
 * `closed` when dismissed. A decline keeps the dialog open with Stripe's message, so the store can try another card.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-invoice-payment-dialog',
  imports: [CurrencyPipe, TranslatePipe, ButtonModule, DialogModule, MessageModule, ProgressSpinnerModule],
  templateUrl: './invoice-payment-dialog.component.html',
  styleUrl: './invoice-payment-dialog.component.scss',
})
export class InvoicePaymentDialogComponent {
  private readonly document = inject(DOCUMENT);

  readonly payment = input<InvoicePayment | null>(null);

  readonly completed = output<void>();
  readonly closed = output<void>();

  private readonly container = viewChild<ElementRef<HTMLElement>>('element');
  private stripe: Stripe | null = null;
  private elements: StripeElements | null = null;
  private element: StripePaymentElement | null = null;
  /** Ignores a mount that finishes after the dialog was closed or reopened with another invoice. */
  private mountId = 0;

  protected readonly state = signal<PaymentState>('loading');
  /** Stripe's own message for a decline or an incomplete form (already localized). */
  protected readonly declineMessage = signal<string | null>(null);
  protected readonly amount = computed(() => (this.payment()?.amountInCents ?? 0) / 100);
  protected readonly currency = computed(() => (this.payment()?.currency ?? 'brl').toUpperCase());

  constructor() {
    effect(() => {
      const payment = this.payment();
      const container = this.container();
      untracked(() => {
        if (payment && container) {
          void this.mount(payment, container.nativeElement);
        } else if (!payment) {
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

  protected async onPay(): Promise<void> {
    const { stripe, elements } = this;
    if (!stripe || !elements || this.state() !== 'ready') {
      return;
    }

    this.state.set('paying');
    this.declineMessage.set(null);

    const { pathname } = this.document.location;
    const { error } = await stripe.confirmPayment({
      elements,
      // Cards (and 3DS) finish here; only redirect-based methods come back through the return URL.
      redirect: 'if_required',
      confirmParams: { return_url: `${this.document.location.origin}${pathname}?invoicePayment=done` },
    });

    if (error) {
      this.declineMessage.set(error.message ?? null);
      this.state.set('ready');
      return;
    }

    this.unmount();
    this.completed.emit();
  }

  private async mount(payment: InvoicePayment, host: HTMLElement): Promise<void> {
    this.unmount();
    const id = ++this.mountId;
    this.declineMessage.set(null);

    if (!payment.publishableKey) {
      this.state.set('mock');
      return;
    }

    this.state.set('loading');
    try {
      const stripe = await stripeFor(payment.publishableKey);
      if (!stripe) {
        throw new Error('Stripe.js unavailable');
      }
      if (id !== this.mountId) {
        return;
      }

      const elements = stripe.elements({ clientSecret: payment.clientSecret, locale: 'auto' });
      const element = elements.create('payment', { layout: 'tabs' });
      element.on('ready', () => {
        if (id === this.mountId) {
          this.state.set('ready');
        }
      });
      element.on('loaderror', () => {
        if (id === this.mountId) {
          this.state.set('failed');
        }
      });
      element.mount(host);

      this.stripe = stripe;
      this.elements = elements;
      this.element = element;
    } catch {
      if (id === this.mountId) {
        this.state.set('failed');
      }
    }
  }

  private unmount(): void {
    this.mountId++;
    this.element?.destroy();
    this.element = null;
    this.elements = null;
    this.stripe = null;
  }
}
