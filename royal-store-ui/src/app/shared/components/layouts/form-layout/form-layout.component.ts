import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  effect,
  inject,
  input,
  linkedSignal,
  untracked,
} from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { Panel } from 'primeng/panel';
import {
  FormRevealService,
  invalidFields,
} from '@app/shared/services/form-reveal.service';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-form-layout',
  imports: [TranslatePipe, Panel],
  templateUrl: './form-layout.component.html',
  styleUrl: './form-layout.component.scss',
  host: {
    // A static `title="..."` also lands on the host element as the native
    // HTML attribute, which pops the raw translation key as a tooltip over
    // every field inside. The input still receives the value.
    '[attr.title]': 'null',
  },
})
export class FormLayoutComponent {
  private readonly host =
    inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly reveal = inject(FormRevealService, { optional: true });

  index = input<number>(1);
  icon = input<string>();
  title = input.required<string>();
  headerDetails = input<string>();
  collapsedPanel = input<boolean>(true);
  toggleable = input<boolean>(true);

  /** Starts from `collapsedPanel`; the user (or a failed submit) can change it. */
  protected readonly collapsed = linkedSignal(() => this.collapsedPanel());

  constructor() {
    // A failed submit opens this section when it holds an invalid field.
    effect(() => {
      if (!this.reveal || this.reveal.requests() === 0) return;
      untracked(() => {
        if (invalidFields(this.host).length > 0) {
          this.collapsed.set(false);
        }
      });
    });
  }

  toggle() {
    this.collapsed.set(!this.collapsed());
  }
}
