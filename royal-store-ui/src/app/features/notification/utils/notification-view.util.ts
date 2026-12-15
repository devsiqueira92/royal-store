import { customerLink } from '@app/features/customer/utils/customer-link.util';
import { cashShiftManagementLink } from '@app/features/cash-shift/utils/cash-shift-link.util';
import { formatDateOnly } from '@app/shared/utils/date-only.util';
import { AppNotification, NotificationSource } from '../interfaces/app-notification.interface';

export interface NotificationLink {
  commands: string[];
  queryParams?: Record<string, string>;
}

/** A notification as the list shows it. */
export interface NotificationView {
  id: string;
  unread: boolean;
  icon: string;
  /** Translation keys, all of them with `params`. The text is its sentences, in order. */
  titleKey: string;
  textKeys: string[];
  params: Record<string, string>;
  createdAt: string;
  /** Where the event is; null when this version of the app has no screen for it. */
  link: NotificationLink | null;
}

/** The screen of each kind of source. The only place that knows it: the API stores no routes. */
const LINKS: Readonly<Record<string, (id: string) => NotificationLink>> = {
  customer: customerLink,
  cashShift: cashShiftManagementLink,
};

const linkTo = ({ type, id }: NotificationSource): NotificationLink | null =>
  LINKS[type]?.(id) ?? null;

type Content = Pick<NotificationView, 'icon' | 'titleKey' | 'textKeys' | 'params'>;

/** Compared as calendar days, never as instants: the day is the store's, wherever it is read from. */
const dayOf = (occurredOn: string, today: Date): 'today' | 'yesterday' | 'past' => {
  const yesterday = new Date(today.getFullYear(), today.getMonth(), today.getDate() - 1);
  if (occurredOn === formatDateOnly(today)) {
    return 'today';
  }
  return occurredOn === formatDateOnly(yesterday) ? 'yesterday' : 'past';
};

const contentOf = (notification: AppNotification, today: Date): Content => {
  switch (notification.type) {
    case 'customerBirthday': {
      const { data, occurredOn } = notification;
      const [, month, day] = occurredOn.split('-');
      return {
        icon: 'pi pi-gift',
        titleKey: 'notification.customerBirthday.title',
        textKeys: [
          `notification.customerBirthday.${dayOf(occurredOn, today)}`,
          `notification.customerBirthday.${data.hasPhone ? 'call' : 'noPhone'}`,
        ],
        params: { name: data.customerName, date: `${day}/${month}` },
      };
    }
    case 'cashShiftPendingValidation': {
      const { data, occurredOn } = notification;
      const [, month, day] = occurredOn.split('-');
      return {
        icon: 'pi pi-wallet',
        titleKey: 'notification.cashShiftPendingValidation.title',
        textKeys: [
          data.operatorName
            ? 'notification.cashShiftPendingValidation.closedOf'
            : 'notification.cashShiftPendingValidation.closed',
          'notification.cashShiftPendingValidation.action',
        ],
        params: { date: `${day}/${month}`, name: data.operatorName ?? '' },
      };
    }
    // The API is deployed apart from the app and may already send a type this version does not know.
    default:
      return {
        icon: 'pi pi-bell',
        titleKey: 'notification.unknown.title',
        textKeys: ['notification.unknown.text'],
        params: {},
      };
  }
};

export const toNotificationView = (
  notification: AppNotification,
  today: Date,
): NotificationView => ({
  id: notification.id,
  unread: notification.readAt === null,
  createdAt: notification.createdAt,
  link: linkTo(notification.source),
  ...contentOf(notification, today),
});
