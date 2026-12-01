import { ChangeDetectionStrategy, Component, computed, inject, OnInit } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { filter, map } from 'rxjs';
import { AccountFacade } from '@app/features/profile/facade/account.facade';
import { OnboardingFlowService } from '../../services/onboarding-flow.service';

/**
 * Full-screen shell of the initial setup: brand, the step progress and the current step. Outside
 * the admin layout on purpose — no menu to wander off to before the setup is done.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-onboarding-layout',
  imports: [RouterOutlet, TranslatePipe, ProgressSpinnerModule],
  templateUrl: './onboarding-layout.component.html',
  styleUrl: './onboarding-layout.component.scss',
})
export class OnboardingLayoutComponent implements OnInit {
  private readonly router = inject(Router);
  private readonly accountFacade = inject(AccountFacade);
  private readonly flow = inject(OnboardingFlowService);

  /** The role decides which steps exist, so nothing renders until the profile answered. */
  protected readonly ready = this.accountFacade.settled('profile');
  protected readonly steps = this.flow.steps;

  private readonly currentPath = toSignal(
    this.router.events.pipe(
      filter(event => event instanceof NavigationEnd),
      map(() => this.lastSegment()),
    ),
    { initialValue: this.lastSegment() },
  );

  protected readonly currentIndex = computed(() =>
    this.steps().findIndex(step => step.path === this.currentPath()),
  );

  protected readonly progress = computed(() => {
    const total = this.steps().length;
    return total ? ((this.currentIndex() + 1) / total) * 100 : 0;
  });

  ngOnInit(): void {
    this.accountFacade.loadProfile();
  }

  private lastSegment(): string {
    return this.router.url.split('?')[0].split('/').filter(Boolean).at(-1) ?? '';
  }
}
