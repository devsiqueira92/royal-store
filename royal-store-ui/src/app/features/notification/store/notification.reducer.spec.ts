import { AuthActions } from '@app/core/auth/store/auth.actions';
import { AppNotification } from '../interfaces/app-notification.interface';
import { NotificationActions } from './notification.actions';
import { notificationFeature, NotificationState } from './notification.reducer';

const item = (id: string, readAt: string | null = null): AppNotification => ({
  id,
  type: 'customerBirthday',
  source: { type: 'customer', id: `customer-${id}` },
  occurredOn: '2026-12-03',
  data: { customerName: id, hasPhone: true },
  createdAt: '2026-12-03T09:00:00Z',
  readAt,
});

const READ_AT = '2026-12-03T10:00:00Z';
const { reducer } = notificationFeature;
const reduce = (state: NotificationState | undefined, ...actions: Parameters<typeof reducer>[1][]) =>
  actions.reduce<NotificationState | undefined>(reducer, state)!;

const loaded = reduce(
  undefined,
  NotificationActions.loadNotifications(),
  NotificationActions.loadNotificationsSuccess({
    page: { items: [item('a'), item('b', READ_AT), item('c')], nextCursor: 'next', hasMore: true },
    append: false,
  }),
  NotificationActions.refreshUnreadCountSuccess({ count: 5 }),
);

const read = (state: NotificationState) =>
  state.list.items.filter(({ readAt }) => readAt).map(({ id }) => id);

describe('notification reducer', () => {
  it('marks one at once and takes it off the count, only the first time', () => {
    const mark = NotificationActions.markAsRead({ id: 'a', readAt: READ_AT });

    expect(read(reduce(loaded, mark))).toEqual(['a', 'b']);
    expect(reduce(loaded, mark).unreadCount).toBe(4);
    expect(reduce(loaded, mark, mark).unreadCount).toBe(4);
  });

  it('keeps when each one was first read', () => {
    const later = '2026-12-04T10:00:00Z';
    const state = reduce(loaded, NotificationActions.markAllAsRead({ upTo: 'x', readAt: later }));

    expect(state.unreadCount).toBe(0);
    expect(state.list.items.map(({ readAt }) => readAt)).toEqual([later, READ_AT, later]);
  });

  it('tells an inbox that failed to load from an empty one', () => {
    const failure = NotificationActions.loadNotificationsFailure({ append: false });
    const failed = reduce(loaded, NotificationActions.loadNotifications(), failure);

    expect(failed.loadFailed).toBe(true);
    expect(reduce(failed, NotificationActions.loadNotifications()).loadFailed).toBe(false);
  });

  it('keeps what is shown when an older page fails', () => {
    const state = reduce(
      loaded,
      NotificationActions.loadMoreNotifications(),
      NotificationActions.loadNotificationsFailure({ append: true }),
    );

    expect(state.loadFailed).toBe(false);
    expect(state.list.items).toHaveLength(3);
    expect(state.list.loadMoreFailed).toBe(true);
  });

  it('leaves nothing behind for the next person to sign in', () => {
    const state = reduce(loaded, AuthActions.logout());

    expect(state.list.items).toEqual([]);
    expect(state.unreadCount).toBe(0);
  });
});
