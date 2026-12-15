import { ChangeDetectionStrategy, Component, input, linkedSignal } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

const STORAGE_PREFIX = 'page-guide:';

/**
 * Banner at the top of a screen: what to do there, step by step, and why. Takes translation keys.
 * Collapsible; with `storageKey`, a closed guide stays closed on the next visit.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-page-guide',
  imports: [TranslatePipe],
  templateUrl: './page-guide.component.html',
  styleUrl: './page-guide.component.scss',
})
export class PageGuideComponent {
  readonly titleKey = input.required<string>();
  readonly stepKeys = input.required<readonly string[]>();
  readonly reasonKey = input.required<string>();
  readonly storageKey = input<string | null>(null);

  protected readonly open = linkedSignal(() => {
    const key = this.storageKey();
    return !key || localStorage.getItem(STORAGE_PREFIX + key) !== 'closed';
  });

  protected onToggle(event: Event): void {
    const open = (event.target as HTMLDetailsElement).open;
    this.open.set(open);
    const key = this.storageKey();
    if (key) {
      localStorage.setItem(STORAGE_PREFIX + key, open ? 'open' : 'closed');
    }
  }
}
