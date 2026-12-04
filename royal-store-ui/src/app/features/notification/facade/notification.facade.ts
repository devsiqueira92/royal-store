import { inject, Injectable } from '@angular/core';
import { Store } from '@ngrx/store';
import { NotificationActions } from '../store/notification.actions';
import { selectList, selectLoadFailed, selectUnreadCount } from '../store/notification.selectors';

@Injectable({ providedIn: 'root' })
export class NotificationFacade {
  private readonly store = inject(Store);

  readonly list = this.store.selectSignal(selectList);
  readonly loadFailed = this.store.selectSignal(selectLoadFailed);
  readonly unreadCount = this.store.selectSignal(selectUnreadCount);

  /** Reads the inbox from the top, and how many are unread. */
  load(): void {
    this.store.dispatch(NotificationActions.loadNotifications());
    this.refreshUnreadCount();
  }

  loadMore(): void {
    this.store.dispatch(NotificationActions.loadMoreNotifications());
  }

  refreshUnreadCount(): void {
    this.store.dispatch(NotificationActions.refreshUnreadCount());
  }

  markAsRead(id: string): void {
    this.store.dispatch(NotificationActions.markAsRead({ id, readAt: new Date().toISOString() }));
  }

  /** Up to the newest one loaded: one that arrived since has not been seen yet. */
  markAllAsRead(): void {
    const [newest] = this.list().items;
    if (newest) {
      this.store.dispatch(
        NotificationActions.markAllAsRead({
          upTo: newest.createdAt,
          readAt: new Date().toISOString(),
        }),
      );
    }
  }
}
