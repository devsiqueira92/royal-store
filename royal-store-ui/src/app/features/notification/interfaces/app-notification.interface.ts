/** The record that caused a notification: enough to open it. */
export interface NotificationSource {
  /** Kind of record (`customer`, `cashShift`). The API may send kinds this version of the app cannot open. */
  type: string;
  id: string;
}

interface NotificationOf<TType extends string, TData> {
  /** The person's own copy: what is marked as read. */
  id: string;
  type: TType;
  source: NotificationSource;
  /** The store's calendar day of the event, `yyyy-MM-dd`. */
  occurredOn: string;
  /** What the text of this type needs. */
  data: TData;
  createdAt: string;
  readAt: string | null;
}

export type CustomerBirthdayNotification = NotificationOf<
  'customerBirthday',
  { customerName: string; hasPhone: boolean }
>;

/** A shift left open was closed by the system at 23:59:59 of `occurredOn`: it waits for validation. */
export type CashShiftPendingValidationNotification = NotificationOf<
  'cashShiftPendingValidation',
  { operatorName: string | null }
>;

/** Wire shape of `GET api/notifications`: one member per type. Each new one is added here. */
export type AppNotification = CustomerBirthdayNotification | CashShiftPendingValidationNotification;
