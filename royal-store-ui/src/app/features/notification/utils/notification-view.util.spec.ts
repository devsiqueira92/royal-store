import {
  AppNotification,
  CashShiftPendingValidationNotification,
  CustomerBirthdayNotification,
} from '../interfaces/app-notification.interface';
import { toNotificationView } from './notification-view.util';

const birthday = (patch: Partial<CustomerBirthdayNotification> = {}): CustomerBirthdayNotification => ({
  id: 'n1',
  type: 'customerBirthday',
  source: { type: 'customer', id: 'c1' },
  occurredOn: '2026-12-03',
  data: { customerName: 'Ana', hasPhone: true },
  createdAt: '2026-12-03T09:00:00.123456+00:00',
  readAt: null,
  ...patch,
});

/** Local time, as the browser has it. */
const at = (month: number, day: number, hour = 12) => new Date(2026, month - 1, day, hour);
const textOf = (notification: AppNotification, today: Date) =>
  toNotificationView(notification, today).textKeys.map(key => key.split('.').at(-1));

describe('toNotificationView', () => {
  it('asks to validate a shift closed by the system and leads to its management page', () => {
    const shift: CashShiftPendingValidationNotification = {
      id: 'n2',
      type: 'cashShiftPendingValidation',
      source: { type: 'cashShift', id: 's1' },
      occurredOn: '2026-12-11',
      data: { operatorName: null },
      createdAt: '2026-12-12T03:00:00Z',
      readAt: null,
    };

    const own = toNotificationView(shift, at(12, 12));
    expect(own.titleKey).toBe('notification.cashShiftPendingValidation.title');
    expect(textOf(shift, at(12, 12))).toEqual(['closed', 'action']);
    expect(own.params).toEqual({ date: '11/12', name: '' });
    expect(own.link).toEqual({ commands: ['/cash-shift/management'], queryParams: { shift: 's1' } });

    const ofAnother = { ...shift, data: { operatorName: 'Ana' } };
    expect(textOf(ofAnother, at(12, 12))).toEqual(['closedOf', 'action']);
  });

  it('says whose birthday it is and leads to the customer', () => {
    const view = toNotificationView(birthday(), at(12, 3));

    expect(view.titleKey).toBe('notification.customerBirthday.title');
    expect(view.params).toEqual({ name: 'Ana', date: '03/12' });
    expect(view.link).toEqual({ commands: ['/customers'], queryParams: { customer: 'c1' } });
    expect(view.unread).toBe(true);
    expect(toNotificationView(birthday({ readAt: '2026-12-03T10:00:00Z' }), at(12, 3)).unread).toBe(false);
  });

  it('tells today, yesterday and other days apart by calendar day, at any hour', () => {
    expect(textOf(birthday(), at(12, 3, 0))).toEqual(['today', 'call']);
    expect(textOf(birthday(), at(12, 3, 23))).toEqual(['today', 'call']);
    expect(textOf(birthday(), at(12, 4, 0))).toEqual(['yesterday', 'call']);
    expect(textOf(birthday(), at(12, 5))).toEqual(['past', 'call']);
    expect(textOf(birthday({ occurredOn: '2026-11-30' }), at(12, 1))).toEqual(['yesterday', 'call']);
  });

  it('does not suggest a call without a phone', () => {
    const noPhone = birthday({ data: { customerName: 'Bia', hasPhone: false } });
    expect(textOf(noPhone, at(12, 3))).toEqual(['today', 'noPhone']);
  });

  it('still shows a type or a source this version does not know', () => {
    const newer = birthday({
      type: 'lowStock' as CustomerBirthdayNotification['type'],
      source: { type: 'product', id: 'p1' },
    });
    const view = toNotificationView(newer, at(12, 3));

    expect(view.titleKey).toBe('notification.unknown.title');
    expect(view.link).toBeNull();
  });
});
