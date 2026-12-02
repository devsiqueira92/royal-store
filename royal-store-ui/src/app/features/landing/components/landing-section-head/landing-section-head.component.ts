import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { RevealOnScrollDirective } from '../../directives/reveal-on-scroll.directive';

/** Centered section header: brand symbol eyebrow, h2 title, optional subtitle. */
@Component({
  selector: 'app-landing-section-head',
  imports: [TranslatePipe, RevealOnScrollDirective],
  template: `
    <header class="head" appRevealOnScroll>
      <span class="head__eyebrow">
        <img class="mark mark--light" src="assets/icons/symbol-small-color.svg" alt="" width="16" height="16" />
        <img class="mark mark--dark" src="assets/icons/symbol-small-reversed.svg" alt="" width="16" height="16" />
        {{ eyebrowKey() | translate }}
      </span>
      <h2 class="head__title">{{ titleKey() | translate }}</h2>
      @if (subtitleKey(); as subtitle) {
        <p class="head__subtitle">{{ subtitle | translate }}</p>
      }
    </header>
  `,
  styleUrl: './landing-section-head.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LandingSectionHeadComponent {
  readonly eyebrowKey = input.required<string>();
  readonly titleKey = input.required<string>();
  readonly subtitleKey = input<string | null>(null);
}
