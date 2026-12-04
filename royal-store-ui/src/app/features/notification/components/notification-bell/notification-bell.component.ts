import {
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { Popover, PopoverModule } from 'primeng/popover';
import { EMPTY, fromEvent, startWith, switchMap, timer } from 'rxjs';
import { NotificationFacade } from '../../facade/notification.facade';
import { NotificationView, toNotificationView } from '../../utils/notification-view.util';
import { NotificationListComponent } from '../notification-list/notification-list.component';

const REFRESH_MS = 5 * 60 * 1000;
const MAX_BADGE = 99;

/**
 * The bell of the app bar: how many notifications are unread, and the inbox behind it.
 *
 * Smart component: keeps the number fresh while the tab is in front, reads the inbox each time it is
 * opened and marks as read.
 */
@Component({
  selector: 'app-notification-bell',
  imports: [TranslatePipe, ButtonModule, PopoverModule, NotificationListComponent],
  templateUrl: './notification-bell.component.html',
  styleUrl: './notification-bell.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotificationBellComponent {
  private readonly facade = inject(NotificationFacade);
  private readonly button = viewChild.required<ElementRef<HTMLButtonElement>>('bell');
  private readonly popover = viewChild.required(Popover);

  protected readonly isOpen = signal(false);
  protected readonly list = this.facade.list;
  protected readonly loadFailed = this.facade.loadFailed;
  protected readonly unreadCount = this.facade.unreadCount;
  protected readonly badge = computed(() =>
    this.unreadCount() > MAX_BADGE ? `${MAX_BADGE}+` : `${this.unreadCount()}`,
  );
  protected readonly items = computed(() => {
    const today = new Date();
    return this.list().items.map(notification => toNotificationView(notification, today));
  });

  constructor() {
    // At once when the tab comes to the front, then every few minutes. A hidden tab asks nothing.
    fromEvent(document, 'visibilitychange')
      .pipe(
        startWith(null),
        switchMap(() => (document.hidden ? EMPTY : timer(0, REFRESH_MS))),
        takeUntilDestroyed(),
      )
      .subscribe(() => this.facade.refreshUnreadCount());
  }

  protected onShow(): void {
    this.isOpen.set(true);
    this.facade.load();
  }

  /** Closed from the keyboard, the focus would be lost with the panel: it goes back to the bell. */
  protected onHide(): void {
    this.isOpen.set(false);
    if (document.activeElement === document.body) {
      this.button().nativeElement.focus();
    }
  }

  protected open({ id, unread }: NotificationView): void {
    if (unread) {
      this.facade.markAsRead(id);
    }
    this.popover().hide();
  }

  protected markAllAsRead(): void {
    this.facade.markAllAsRead();
  }

  protected reload(): void {
    this.facade.load();
  }

  protected loadMore(): void {
    this.facade.loadMore();
  }
}
