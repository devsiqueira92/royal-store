import { inject } from '@angular/core';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { Store } from '@ngrx/store';
import { catchError, EMPTY, filter, map, mergeMap, of, switchMap, withLatestFrom } from 'rxjs';
import { NotificationInboxService } from '../services/notification-inbox.service';
import { NotificationActions } from './notification.actions';
import { selectList } from './notification.selectors';

/** First page and next pages in one stream, as in the products list: reading the inbox again drops a
 * next page still in flight. */
export const loadNotifications = createEffect(
  (
    actions$ = inject(Actions),
    store = inject(Store),
    service = inject(NotificationInboxService),
  ) =>
    actions$.pipe(
      ofType(NotificationActions.loadNotifications, NotificationActions.loadMoreNotifications),
      withLatestFrom(store.select(selectList)),
      filter(
        ([action, list]) =>
          action.type === NotificationActions.loadNotifications.type || list.isLoadingMore,
      ),
      switchMap(([action, list]) => {
        const append = action.type === NotificationActions.loadMoreNotifications.type;
        return service.getPage(append ? { cursor: list.nextCursor ?? undefined } : undefined).pipe(
          map(page => NotificationActions.loadNotificationsSuccess({ page, append })),
          catchError(() => of(NotificationActions.loadNotificationsFailure({ append }))),
        );
      }),
    ),
  { functional: true },
);

/** A failure keeps the last number: the next refresh corrects it. */
export const refreshUnreadCount = createEffect(
  (actions$ = inject(Actions), service = inject(NotificationInboxService)) =>
    actions$.pipe(
      ofType(NotificationActions.refreshUnreadCount),
      switchMap(() =>
        service.getUnreadCount().pipe(
          map(count => NotificationActions.refreshUnreadCountSuccess({ count })),
          catchError(() => EMPTY),
        ),
      ),
    ),
  { functional: true },
);

/** `mergeMap`: opening two in a row marks both. Saved or refused, the count is asked again, so the
 * badge ends up with what the API has. */
export const markAsRead = createEffect(
  (actions$ = inject(Actions), service = inject(NotificationInboxService)) =>
    actions$.pipe(
      ofType(NotificationActions.markAsRead, NotificationActions.markAllAsRead),
      mergeMap(action =>
        (action.type === NotificationActions.markAsRead.type
          ? service.markAsRead(action.id)
          : service.markAllAsRead(action.upTo)
        ).pipe(
          map(() => NotificationActions.refreshUnreadCount()),
          catchError(() => of(NotificationActions.refreshUnreadCount())),
        ),
      ),
    ),
  { functional: true },
);
