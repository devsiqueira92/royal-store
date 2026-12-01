import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

/**
 * Frame of a regular setup step: icon, title and subtitle over a card that holds the step's own
 * content and, in the `[actions]` slot, its buttons. Presentational only.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-onboarding-step-page',
  imports: [TranslatePipe],
  templateUrl: './onboarding-step-page.component.html',
  styleUrl: './onboarding-step-page.component.scss',
})
export class OnboardingStepPageComponent {
  icon = input.required<string>();
  titleKey = input.required<string>();
  subtitleKey = input.required<string>();
  /** Shows the "Opcional" badge beside the title. */
  optional = input(false);
}
