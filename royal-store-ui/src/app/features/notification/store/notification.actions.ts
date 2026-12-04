import { createActionGroup, emptyProps, props } from '@ngrx/store';
import { CursorPage } from '@app/shared/interfaces/cursor-page.interface';
import { AppNotification } from '../interfaces/app-notification.interface';

export const NotificationActions = createActionGroup({
  source: 'Notification',
  events: {
    'Load Notifications': emptyProps(),
    'Load More Notifications': emptyProps(),
    'Load Notifications Success': props<{ page: CursorPage<AppNotification>; append: boolean }>(),
    'Load Notifications Failure': props<{ append: boolean }>(),
    'Refresh Unread Count': emptyProps(),
    'Refresh Unread Count Success': props<{ count: number }>(),
    'Mark As Read': props<{ id: string; readAt: string }>(),
    'Mark All As Read': props<{ upTo: string; readAt: string }>(),
  },
});
