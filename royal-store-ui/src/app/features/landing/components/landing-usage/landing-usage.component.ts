import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { LandingUsage } from '../../models/landing.model';
import { RevealOnScrollDirective } from '../../directives/reveal-on-scroll.directive';
import { LandingSectionHeadComponent } from '../landing-section-head/landing-section-head.component';
import { PosUsageAnimationComponent } from '../pos-usage-animation/pos-usage-animation.component';
import { DashboardUsageAnimationComponent } from '../dashboard-usage-animation/dashboard-usage-animation.component';

/** "How it works": numbered steps beside a looping SVG of the real screen. */
@Component({
  selector: 'app-landing-usage',
  imports: [
    TranslatePipe,
    RevealOnScrollDirective,
    LandingSectionHeadComponent,
    PosUsageAnimationComponent,
    DashboardUsageAnimationComponent,
  ],
  templateUrl: './landing-usage.component.html',
  styleUrl: './landing-usage.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LandingUsageComponent {
  readonly sectionId = input.required<string>();
  readonly usages = input.required<readonly LandingUsage[]>();
  /** Active language, for prices inside the animations. */
  readonly lang = input.required<string>();
}
