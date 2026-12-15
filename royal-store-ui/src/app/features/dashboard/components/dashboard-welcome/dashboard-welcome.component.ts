import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';

export type DayPeriod = 'morning' | 'afternoon' | 'evening';

interface Shortcut {
  readonly labelKey: string;
  readonly icon: string;
  readonly route: string;
}

/** Greeting at the top of the home page, with the day's date and shortcuts to the daily screens. Presentational. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-dashboard-welcome',
  imports: [RouterLink, TranslatePipe, ButtonModule],
  templateUrl: './dashboard-welcome.component.html',
  styleUrl: './dashboard-welcome.component.scss',
})
export class DashboardWelcomeComponent {
  /** First name; null while the session loads. */
  readonly name = input<string | null>(null);
  readonly period = input.required<DayPeriod>();
  /** Today, already formatted in the user's language. */
  readonly dateLabel = input.required<string>();

  protected readonly shortcuts: readonly Shortcut[] = [
    { labelKey: 'dashboard.home.shortcuts.pos', icon: 'pi pi-shopping-cart', route: '/sales' },
    { labelKey: 'dashboard.home.shortcuts.cashShift', icon: 'pi pi-money-bill', route: '/cash-shift' },
    { labelKey: 'dashboard.home.shortcuts.products', icon: 'pi pi-box', route: '/products' },
    { labelKey: 'dashboard.home.shortcuts.expenses', icon: 'pi pi-wallet', route: '/expenses' },
  ];
}
