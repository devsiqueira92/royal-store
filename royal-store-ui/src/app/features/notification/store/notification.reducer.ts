import { createFeature, createReducer, on } from '@ngrx/store';
import { AuthActions } from '@app/core/auth/store/auth.actions';
import {
  initialPagedListState,
  pagedList,
  PagedListState,
} from '@app/shared/utils/paged-list-state.util';
import { AppNotification } from '../interfaces/app-notification.interface';
import { NotificationActions } from './notification.actions';

export interface NotificationState {
  list: PagedListState<AppNotification, never>;
  /** The last first-page request failed: an empty list is not an empty inbox. */
  loadFailed: boolean;
  unreadCount: number;
}

const initialState: NotificationState = {
  list: initialPagedListState<AppNotification, never>(),
  loadFailed: false,
  unreadCount: 0,
};

/** Marked at once, without waiting for the API; the effects ask for the real count afterwards. */
const markRead = (
  state: NotificationState,
  readAt: string,
  unreadCount: number,
  matches: (notification: AppNotification) => boolean,
): NotificationState => ({
  ...state,
  unreadCount,
  list: {
    ...state.list,
    items: state.list.items.map(item =>
      item.readAt === null && matches(item) ? { ...item, readAt } : item,
    ),
  },
});

export const notificationFeature = createFeature({
  name: 'notification',
  reducer: createReducer(
    initialState,
    // What is on screen stays while the inbox is read again.
    on(NotificationActions.loadNotifications, (state): NotificationState => ({
      ...state,
      loadFailed: false,
      list: pagedList.firstPageRequested(state.list, undefined),
    })),
    on(NotificationActions.loadMoreNotifications, (state): NotificationState => ({
      ...state,
      list: pagedList.nextPageRequested(state.list),
    })),
    on(
      NotificationActions.loadNotificationsSuccess,
      (state, { page, append }): NotificationState => ({
        ...state,
        list: pagedList.pageLoaded(state.list, page, append),
      }),
    ),
    on(NotificationActions.loadNotificationsFailure, (state, { append }): NotificationState => ({
      ...state,
      loadFailed: !append,
      list: pagedList.pageFailed(state.list, append),
    })),
    on(NotificationActions.refreshUnreadCountSuccess, (state, { count }): NotificationState => ({
      ...state,
      unreadCount: count,
    })),
    on(NotificationActions.markAsRead, (state, { id, readAt }): NotificationState => {
      const unread = state.list.items.some(item => item.id === id && item.readAt === null);
      return markRead(
        state,
        readAt,
        unread ? Math.max(0, state.unreadCount - 1) : state.unreadCount,
        item => item.id === id,
      );
    }),
    on(NotificationActions.markAllAsRead, (state, { readAt }): NotificationState =>
      markRead(state, readAt, 0, () => true),
    ),
    on(AuthActions.logout, (): NotificationState => initialState),
  ),
});
