import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { OnboardingStepActionsComponent } from '../../components/onboarding-step-actions/onboarding-step-actions.component';
import { ThemeSketchComponent } from '../../components/theme-sketch/theme-sketch.component';
import { OnboardingFlowService, OnboardingTheme } from '../../services/onboarding-flow.service';

interface ThemeChoice {
  value: OnboardingTheme;
  icon: string;
  key: string;
}

/**
 * Step 1 — light or dark. Two panels: the choice on the left, a sketch of the app on the right that
 * takes the selected theme at once. The app itself switches when the user moves on.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-onboarding-theme',
  imports: [TranslatePipe, OnboardingStepActionsComponent, ThemeSketchComponent],
  templateUrl: './onboarding-theme.component.html',
  styleUrl: './onboarding-theme.component.scss',
})
export class OnboardingThemeComponent {
  private readonly flow = inject(OnboardingFlowService);

  protected readonly theme = this.flow.theme;
  protected readonly isDark = computed(() => this.theme() === 'dark');
  protected readonly isLast = computed(() => this.flow.isLast('theme'));
  protected readonly finishing = this.flow.finishing;

  protected readonly choices: ThemeChoice[] = [
    { value: 'light', icon: 'pi pi-sun', key: 'light' },
    { value: 'dark', icon: 'pi pi-moon', key: 'dark' },
  ];

  protected select(theme: OnboardingTheme): void {
    this.flow.setTheme(theme);
  }

  protected onNext(): void {
    this.flow.applyTheme();
    this.flow.next('theme');
  }
}
