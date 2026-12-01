import { ChangeDetectionStrategy, Component, computed, inject, OnInit } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { InputNumberModule } from 'primeng/inputnumber';
import { SkeletonModule } from 'primeng/skeleton';
import { TooltipModule } from 'primeng/tooltip';
import { SwitchComponent } from '@app/shared/components/switch/switch.component';
import { PaymentMethodTypePipe } from '@app/shared/pipes/payment-method-type.pipe';
import { PaymentMethodTypeDescriptionPipe } from '@app/shared/pipes/payment-method-type-description.pipe';
import { PaymentMethodFacade } from '@app/features/payment-method/facade/payment-method.facade';
import { PaymentMethod } from '@app/features/payment-method/interfaces/payment-method.interface';
import {
  MAX_INSTALLMENTS_LIMIT,
  MIN_INSTALLMENTS,
} from '@app/features/profile/utils/preferences-options.util';
import { OnboardingStepActionsComponent } from '../../components/onboarding-step-actions/onboarding-step-actions.component';
import { OnboardingStepPageComponent } from '../../components/onboarding-step-page/onboarding-step-page.component';
import { OnboardingFlowService } from '../../services/onboarding-flow.service';

/**
 * Admin step — which payment methods the store takes. Same rows as the payment methods screen
 * (method, explanation, switch), without the details drawer; each switch saves at once. Also asks
 * the most installments accepted on credit, saved with the preferences at the end.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-onboarding-payment-methods',
  imports: [
    FormsModule,
    InputNumberModule,
    TranslatePipe,
    SkeletonModule,
    TooltipModule,
    SwitchComponent,
    PaymentMethodTypePipe,
    PaymentMethodTypeDescriptionPipe,
    OnboardingStepActionsComponent,
    OnboardingStepPageComponent,
  ],
  templateUrl: './onboarding-payment-methods.component.html',
  styleUrl: './onboarding-payment-methods.component.scss',
})
export class OnboardingPaymentMethodsComponent implements OnInit {
  private readonly flow = inject(OnboardingFlowService);
  private readonly paymentMethodFacade = inject(PaymentMethodFacade);

  protected readonly paymentMethods = toSignal(this.paymentMethodFacade.paymentMethods$, {
    initialValue: [] as PaymentMethod[],
  });
  protected readonly isLoading = toSignal(this.paymentMethodFacade.isLoading$, { initialValue: false });
  protected readonly activeCount = computed(() => this.paymentMethods().filter(method => method.active).length);
  protected readonly isLast = computed(() => this.flow.isLast('paymentMethods'));
  protected readonly finishing = this.flow.finishing;
  protected readonly maxInstallments = this.flow.maxInstallments;
  protected readonly minInstallments = MIN_INSTALLMENTS;
  protected readonly maxInstallmentsLimit = MAX_INSTALLMENTS_LIMIT;

  ngOnInit(): void {
    this.paymentMethodFacade.loadPaymentMethods();
  }

  protected onActiveChange(paymentMethod: PaymentMethod, active: boolean): void {
    if (active === paymentMethod.active) {
      return;
    }
    if (active) {
      this.paymentMethodFacade.activate(paymentMethod.id);
    } else {
      this.paymentMethodFacade.deactivate(paymentMethod.id);
    }
  }

  protected onInstallmentsChange(value: number | null): void {
    if (value !== null && value >= MIN_INSTALLMENTS && value <= MAX_INSTALLMENTS_LIMIT) {
      this.flow.maxInstallments.set(value);
    }
  }

  protected onBack(): void {
    this.flow.back('paymentMethods');
  }

  protected onNext(): void {
    this.flow.next('paymentMethods');
  }
}
