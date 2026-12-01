import { PaymentMethod } from '@app/features/payment-method/interfaces/payment-method.interface';
import { CardPaymentType } from './payment.interface';
import {
  PaymentMethodType,
  paymentMethodTypeKey,
} from '@app/shared/enum/payment-method-type.enum';

/** The fiscal payment code the backend's catalog seeds for cashback/loyalty redemption
 * (`FiscalPaymentType.CashbackOrLoyalty` on the API) — a payment line resolving to this code is a
 * cashback settlement, never real tender. */
export const CASHBACK_FISCAL_TYPE = 19;

/** Fiscal code of cash (`FiscalPaymentType.Cash`): the one method that can give change. */
export const CASH_FISCAL_TYPE = 1;

/** Fiscal codes (`FiscalPaymentType` on the API) of the methods charged on a card. */
const CARD_TYPE_BY_FISCAL_CODE: Readonly<Record<number, CardPaymentType>> = {
  3: 'credit',
  4: 'debit',
  5: 'store',
};

const ICON_BY_CARD_TYPE: Readonly<Record<CardPaymentType, string>> = {
  credit: 'pi pi-credit-card',
  debit: 'pi pi-building-columns',
  store: 'pi pi-shop',
};

/** Icon of each non-card method; card methods take theirs from `ICON_BY_CARD_TYPE`. */
const ICON_BY_METHOD: Readonly<Partial<Record<PaymentMethodType, string>>> = {
  [PaymentMethodType.Cash]: 'pi pi-money-bill',
  [PaymentMethodType.PixDynamic]: 'pi pi-bolt',
  [PaymentMethodType.PixStatic]: 'pi pi-bolt',
  [PaymentMethodType.GiftCard]: 'pi pi-gift',
};

/**
 * One row of the payment-method picker: a real, tenant-configured catalog entry (method and
 * discount as the backend defines them). The label is the method's translation key, so it shows in
 * the user's language. `cardType` and `fiscalType` come from the catalog's fiscal `paymentType`
 * code, and `icon` from the method.
 */
export interface SelectablePaymentMethod {
  id: string;
  label: string;
  labelIsKey: boolean;
  /** Catalog discount as a whole percentage (0-100). */
  discount: number;
  icon: string;
  cardType: CardPaymentType | null;
  /** Paid in cash, so the cashier can type what was handed over and get the change. */
  isCash: boolean;
  /** Numeric fiscal payment code the backend expects on the charge payload. */
  fiscalType: number;
}

/**
 * Builds the picker list: every active catalog method, in the order the API returns them. The
 * cashback settlement method is left out — redeeming cashback is its own toggle, never a tender.
 */
export function toSelectableOptions(
  methods: PaymentMethod[],
): SelectablePaymentMethod[] {
  return methods
    .map(toSelectableOption)
    .filter(option => option.fiscalType !== CASHBACK_FISCAL_TYPE);
}

function toSelectableOption(method: PaymentMethod): SelectablePaymentMethod {
  const fiscalType = resolveFiscalType(method.paymentType);
  const cardType = CARD_TYPE_BY_FISCAL_CODE[fiscalType] ?? null;

  return {
    id: method.id,
    label: paymentMethodTypeKey(method.paymentMethod),
    labelIsKey: true,
    discount: method.discount,
    icon: cardType
      ? ICON_BY_CARD_TYPE[cardType]
      : (ICON_BY_METHOD[method.paymentMethod] ?? 'pi pi-wallet'),
    cardType,
    isCash: fiscalType === CASH_FISCAL_TYPE,
    fiscalType,
  };
}

/** The catalog's fiscal payment code (e.g. "01", "19") as the number the backend expects. */
export function resolveFiscalType(paymentType: string): number {
  return Number.parseInt(paymentType, 10);
}
