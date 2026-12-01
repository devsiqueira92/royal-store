import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { Panel } from 'primeng/panel';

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
  index = input<number>(1);
  icon = input<string>();
  title = input.required<string>();
  headerDetails = input<string>();
  collapsedPanel = input<boolean>(true);
  toggleable = input<boolean>(true);
}
