import { ChangeDetectionStrategy, Component, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { RevealOnScrollDirective } from '../../directives/reveal-on-scroll.directive';

/** Closing call to action before the footer. */
@Component({
  selector: 'app-landing-final-cta',
  imports: [RouterLink, TranslatePipe, RevealOnScrollDirective],
  templateUrl: './landing-final-cta.component.html',
  styleUrl: './landing-final-cta.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LandingFinalCtaComponent {
  /** Asks the page to scroll to the founder program. */
  readonly viewFounders = output<void>();
}
