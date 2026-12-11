import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { LandingFounderBenefit } from '../../models/landing.model';
import { RevealOnScrollDirective } from '../../directives/reveal-on-scroll.directive';
import { LandingSectionHeadComponent } from '../landing-section-head/landing-section-head.component';

/** Founder program of the beta: the benefits, the slot limit and the discount's conditions. */
@Component({
  selector: 'app-landing-founders',
  imports: [RouterLink, TranslatePipe, RevealOnScrollDirective, LandingSectionHeadComponent],
  templateUrl: './landing-founders.component.html',
  styleUrl: './landing-founders.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LandingFoundersComponent {
  readonly sectionId = input.required<string>();
  readonly benefits = input.required<readonly LandingFounderBenefit[]>();
}
