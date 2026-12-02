import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { LandingFeature } from '../../models/landing.model';
import { RevealOnScrollDirective } from '../../directives/reveal-on-scroll.directive';
import { LandingSectionHeadComponent } from '../landing-section-head/landing-section-head.component';

/** Feature grid: base modules first, add-ons tagged. */
@Component({
  selector: 'app-landing-features',
  imports: [TranslatePipe, RevealOnScrollDirective, LandingSectionHeadComponent],
  templateUrl: './landing-features.component.html',
  styleUrl: './landing-features.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LandingFeaturesComponent {
  readonly sectionId = input.required<string>();
  readonly features = input.required<readonly LandingFeature[]>();
}
