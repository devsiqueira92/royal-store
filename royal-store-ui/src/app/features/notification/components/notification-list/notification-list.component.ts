import { DatePipe, NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { SkeletonModule } from 'primeng/skeleton';
import { NotificationView } from '../../utils/notification-view.util';

/** The inbox. Presentational: an item is a link to its event, and opening it is also emitted. */
@Component({
  selector: 'app-notification-list',
  imports: [DatePipe, NgTemplateOutlet, RouterLink, TranslatePipe, ButtonModule, SkeletonModule],
  templateUrl: './notification-list.component.html',
  styleUrl: './notification-list.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotificationListComponent {
  readonly items = input.required<readonly NotificationView[]>();
  readonly loading = input(false);
  readonly failed = input(false);
  readonly hasMore = input(false);
  readonly loadingMore = input(false);
  readonly moreFailed = input(false);

  readonly opened = output<NotificationView>();
  readonly retried = output<void>();
  readonly moreRequested = output<void>();
}
