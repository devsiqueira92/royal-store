import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';

/** Back / skip / continue row shared by every setup step. Presentational only. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-onboarding-step-actions',
  imports: [ButtonModule, TranslatePipe],
  templateUrl: './onboarding-step-actions.component.html',
  styleUrl: './onboarding-step-actions.component.scss',
})
export class OnboardingStepActionsComponent {
  showBack = input(true);
  /** Optional steps offer "Pular": leave without saving anything. */
  showSkip = input(false);
  /** The last step finishes the setup instead of moving on. */
  isLast = input(false);
  loading = input(false);
  nextDisabled = input(false);

  back = output<void>();
  skip = output<void>();
  next = output<void>();
}
