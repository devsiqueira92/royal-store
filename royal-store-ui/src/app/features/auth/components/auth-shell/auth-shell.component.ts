import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { LandingHeroVisualComponent } from '@app/features/landing/components/landing-hero-visual/landing-hero-visual.component';

/**
 * Frame shared by every authentication screen.
 *
 * Same look as the public landing page: `--ls-*` tokens, gradient backdrop,
 * glass surfaces and the landing hero illustration in the side panel.
 *
 * It is presentational: pages project their form into `<ng-content>`.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-auth-shell',
  imports: [RouterLink, TranslatePipe, LandingHeroVisualComponent],
  templateUrl: './auth-shell.component.html',
  styleUrl: './auth-shell.component.scss',
})
export class AuthShellComponent {
  protected readonly bulletKeys = [
    'auth.shell.bullet1',
    'auth.shell.bullet2',
    'auth.shell.bullet3',
  ];
}
