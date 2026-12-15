import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { SkeletonModule } from 'primeng/skeleton';
import { SetupTask } from '../../interfaces/home.interface';

/** First-setup tasks with their progress; each pending one links to the screen where it is done. Presentational. */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-dashboard-setup-checklist',
  imports: [RouterLink, TranslatePipe, ButtonModule, SkeletonModule],
  templateUrl: './dashboard-setup-checklist.component.html',
  styleUrl: './dashboard-setup-checklist.component.scss',
})
export class DashboardSetupChecklistComponent {
  readonly tasks = input.required<readonly SetupTask[]>();
  readonly loading = input(false);
  readonly error = input<string | null>(null);
  readonly retry = output<void>();

  protected readonly doneCount = computed(() => this.tasks().filter(t => t.done).length);
  protected readonly percent = computed(() => {
    const total = this.tasks().length;
    return total ? Math.round((this.doneCount() / total) * 100) : 0;
  });
}
