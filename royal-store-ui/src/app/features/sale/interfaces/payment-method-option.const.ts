import {
  CardBrand,
  PaymentFee,
  PaymentMethod,
  SettlementTerms,
} from '@app/features/payment-method/interfaces/payment-method.interface';
import { CARD_BRANDS } from '@app/features/payment-method/utils/payment-method-form.util';
import { CardPaymentType } from './payment.interface';
import { PaymentMethodType } from '@app/shared/enum/payment-method-type.enum';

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
  [PaymentMethodType.BankSlip]: 'pi pi-barcode',
};

export function paymentMethodIcon(method: PaymentMethodType): string {
  const cardType = CARD_TYPE_BY_FISCAL_CODE[method];
  return cardType ? ICON_BY_CARD_TYPE[cardType] : (ICON_BY_METHOD[method] ?? 'pi pi-wallet');
}

/**
 * One row of the payment-method picker: a real, tenant-configured catalog entry, with what its
 * configuration allows at the checkout. `cardType` and `fiscalType` come from the catalog's fiscal
 * `paymentType` code, and `icon` from the method.
 */
export interface SelectablePaymentMethod {
  id: string;
  /** The store's own name for the method. */
  label: string;
  /** Catalog discount as a whole percentage (0-100). */
  discount: number;
  icon: string;
  cardType: CardPaymentType | null;
  /** Brands to choose from; empty for methods that are not a card. */
  brands: readonly CardBrand[];
  /** Most installments the method accepts (1 = paid in full only). */
  maxInstallments: number;
  /** Fees the customer pays on top of the sale; empty when the store pays them. */
  passedFees: readonly PaymentFee[];
  /** When the money reaches the store: an anticipation fee is charged for the months brought forward. */
  settlement: SettlementTerms;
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
    label: method.name,
    discount: method.discount,
    icon: paymentMethodIcon(method.paymentMethod),
    cardType,
    // A card configured without brands accepts any.
    brands: !cardType ? [] : method.acceptedBrands.length ? method.acceptedBrands : CARD_BRANDS,
    maxInstallments: method.maxInstallments,
    passedFees: method.passFeesToCustomer ? method.fees : [],
    settlement: {
      settlementDays: method.settlementDays,
      settlementIntervalDays: method.settlementIntervalDays,
    },
    isCash: fiscalType === CASH_FISCAL_TYPE,
    fiscalType,
  };
}

/** The catalog's fiscal payment code (e.g. "01", "19") as the number the backend expects. */
export function resolveFiscalType(paymentType: string): number {
  return Number.parseInt(paymentType, 10);
}
