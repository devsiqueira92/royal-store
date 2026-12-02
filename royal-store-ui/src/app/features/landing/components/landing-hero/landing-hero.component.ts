import { ChangeDetectionStrategy, Component, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { LandingHeroVisualComponent } from '../landing-hero-visual/landing-hero-visual.component';

/** Above-the-fold hero: headline, two CTAs and the animated module diagram. */
@Component({
  selector: 'app-landing-hero',
  imports: [RouterLink, TranslatePipe, LandingHeroVisualComponent],
  templateUrl: './landing-hero.component.html',
  styleUrl: './landing-hero.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LandingHeroComponent {
  /** Asks the page to scroll to the "how it works" section. */
  readonly seeHowItWorks = output<void>();
}
