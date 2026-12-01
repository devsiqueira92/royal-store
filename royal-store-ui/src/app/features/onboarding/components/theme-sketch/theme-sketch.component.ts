import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/**
 * Wireframe of the app — menu, header, stat cards, chart and a table — painted in the given theme,
 * whatever theme the app itself is in. Decorative: hidden from assistive technology.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-theme-sketch',
  templateUrl: './theme-sketch.component.html',
  styleUrl: './theme-sketch.component.scss',
  host: {
    'aria-hidden': 'true',
    '[class.sketch--dark]': 'dark()',
  },
})
export class ThemeSketchComponent {
  dark = input(false);

  protected readonly navItems = [0, 1, 2, 3, 4, 5];
  protected readonly bars = [42, 64, 50, 78, 58, 88, 70];
  protected readonly rows = [0, 1, 2, 3];
}
