import { ChangeDetectionStrategy, Component, computed, effect, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { InputNumberModule } from 'primeng/inputnumber';
import { SkeletonModule } from 'primeng/skeleton';
import { TooltipModule } from 'primeng/tooltip';
import { SwitchComponent } from '@app/shared/components/switch/switch.component';
import { LoyaltyTierFacade } from '@app/core/loyalty-tier/facade/loyalty-tier.facade';
import { LoyaltyTier } from '@app/core/loyalty-tier/interfaces/loyalty-tier.interface';
import { OnboardingStepActionsComponent } from '../../components/onboarding-step-actions/onboarding-step-actions.component';
import { OnboardingStepPageComponent } from '../../components/onboarding-step-page/onboarding-step-page.component';
import { OnboardingFlowService } from '../../services/onboarding-flow.service';

interface LoyaltyChoice {
  value: boolean;
  icon: string;
  key: 'yes' | 'no';
}

const MIN_CASHBACK = 0;
const MAX_CASHBACK = 100;

/**
 * Admin step — whether the store runs the loyalty program. "Sim" lists the tiers like the payment
 * methods step: name, explanation, the cashback rate (saved when the field is left) and a switch
 * (saved at once). Tiers start inactive; the choice itself is saved with the preferences at the end
 * and decides whether "Fidelidade" shows in the menu.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-onboarding-loyalty',
  imports: [
    FormsModule,
    TranslatePipe,
    InputNumberModule,
    SkeletonModule,
    TooltipModule,
    SwitchComponent,
    OnboardingStepActionsComponent,
    OnboardingStepPageComponent,
  ],
  templateUrl: './onboarding-loyalty.component.html',
  styleUrl: './onboarding-loyalty.component.scss',
})
export class OnboardingLoyaltyComponent {
  private readonly flow = inject(OnboardingFlowService);
  private readonly loyaltyTierFacade = inject(LoyaltyTierFacade);

  protected readonly useLoyalty = this.flow.useLoyalty;
  protected readonly isLast = computed(() => this.flow.isLast('loyalty'));
  protected readonly finishing = this.flow.finishing;
  protected readonly minCashback = MIN_CASHBACK;
  protected readonly maxCashback = MAX_CASHBACK;

  protected readonly tiers = toSignal(this.loyaltyTierFacade.loyaltyTiers$, {
    initialValue: [] as LoyaltyTier[],
  });
  protected readonly isLoading = toSignal(this.loyaltyTierFacade.isLoading$, { initialValue: false });
  protected readonly activeCount = computed(() => this.tiers().filter(tier => tier.isActive).length);

  /** Cashback typed but not saved yet, by tier id. */
  private readonly drafts = signal<Readonly<Record<string, number | null>>>({});

  protected readonly choices: LoyaltyChoice[] = [
    { value: true, icon: 'pi pi-star', key: 'yes' },
    { value: false, icon: 'pi pi-ban', key: 'no' },
  ];

  constructor() {
    let loaded = false;
    effect(() => {
      // Tiers are only needed once the user opts in.
      if (this.useLoyalty() && !loaded) {
        loaded = true;
        this.loyaltyTierFacade.loadLoyaltyTiers();
      }
    });
  }

  protected select(useLoyalty: boolean): void {
    this.flow.useLoyalty.set(useLoyalty);
  }

  protected cashbackOf(tier: LoyaltyTier): number | null {
    const draft = this.drafts()[tier.id];
    return draft === undefined ? tier.cashbackPercentage : draft;
  }

  protected onCashbackChange(tier: LoyaltyTier, value: number | null): void {
    this.drafts.update(drafts => ({ ...drafts, [tier.id]: value }));
  }

  /** Saved when the field is left, only if the rate changed and is valid. */
  protected saveCashback(tier: LoyaltyTier): void {
    const value = this.drafts()[tier.id];
    if (value === undefined) {
      return;
    }

    this.drafts.update(({ [tier.id]: _, ...rest }) => rest);
    if (value === null || value < MIN_CASHBACK || value > MAX_CASHBACK || value === tier.cashbackPercentage) {
      return;
    }

    this.loyaltyTierFacade.updateLoyaltyTier(tier.id, {
      cashbackPercentage: value,
      cashbackValidityDays: tier.cashbackValidityDays,
    });
  }

  protected onActiveChange(tier: LoyaltyTier, active: boolean): void {
    if (active === tier.isActive) {
      return;
    }
    if (active) {
      this.loyaltyTierFacade.activate(tier.id);
    } else {
      this.loyaltyTierFacade.deactivate(tier.id);
    }
  }

  protected onBack(): void {
    this.flow.back('loyalty');
  }

  protected onNext(): void {
    this.flow.next('loyalty');
  }
}
