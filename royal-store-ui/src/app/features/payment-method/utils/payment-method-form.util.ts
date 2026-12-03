import { PaymentMethodType } from '@app/shared/enum/payment-method-type.enum';
import {
  CardBrand,
  PaymentFee,
  PaymentFeeDraft,
  PaymentFeeType,
} from '../interfaces/payment-method.interface';

/** Same limit as the API (`Payment.MaxInstallmentsLimit`). */
export const MAX_INSTALLMENTS_LIMIT = 24;

/** Brand names are proper nouns: not translated. `other` has its own key. */
export const CARD_BRAND_LABELS: Readonly<Record<Exclude<CardBrand, 'other'>, string>> = {
  visa: 'Visa',
  mastercard: 'Mastercard',
  elo: 'Elo',
  amex: 'American Express',
  hipercard: 'Hipercard',
  diners: 'Diners Club',
  aura: 'Aura',
  cabal: 'Cabal',
};

export const CARD_BRANDS: readonly CardBrand[] = [
  ...(Object.keys(CARD_BRAND_LABELS) as Exclude<CardBrand, 'other'>[]),
  'other',
];

export const FEE_TYPES: readonly PaymentFeeType[] = [
  'acquirer',
  'bank',
  'transaction',
  'anticipation',
  'issuance',
  'lateFine',
  'lateInterest',
  'other',
];

/** What stops a fee from being saved; the key of its message under `paymentMethod.fees.issue`. */
export type FeeIssue =
  | 'valueRequired'
  | 'percentageTooHigh'
  | 'installmentsTooHigh'
  | 'brandNotAccepted'
  | 'duplicated';

/** Fiscal code the API expects ("03"). */
export const toFiscalCode = (type: PaymentMethodType): string => String(type).padStart(2, '0');

const CARD_CODES: ReadonlySet<string> = new Set(
  [PaymentMethodType.CreditCard, PaymentMethodType.DebitCard, PaymentMethodType.StoreCard].map(toFiscalCode),
);

export const isCardCode = (code: string | null | undefined): boolean => !!code && CARD_CODES.has(code);

/** Only these accrue over time; every other fee is charged once. */
export const hasPeriod = (type: PaymentFeeType): boolean => type === 'lateInterest' || type === 'anticipation';

/** The form names are compared in, as the API does. */
export const normalizeName = (name: string): string => name.trim().toUpperCase();

/** On cards the acquirer's rates have their own table, so a new row starts as the flat charge. */
export const newFee = (isCard: boolean): PaymentFeeDraft => ({
  type: isCard ? 'transaction' : 'issuance',
  valueType: isCard ? 'fixed' : 'percentage',
  value: null,
  brand: null,
  installments: null,
  period: null,
  description: null,
});

/**
 * Copy of a fee for the next installment count, so a brand's 1x, 2x, 3x… is typed in sequence. Past
 * the maximum (or with no count) it is a plain copy, for the user to change the brand.
 */
export const nextFee = (fee: PaymentFeeDraft, maxInstallments: number): PaymentFeeDraft => ({
  ...fee,
  value: null,
  installments:
    fee.installments !== null && fee.installments < maxInstallments ? fee.installments + 1 : fee.installments,
});

/** Applies a change, keeping the period consistent with the type. */
export const patchFee = <T extends PaymentFeeDraft>(fee: T, patch: Partial<PaymentFeeDraft>): T => {
  const next = { ...fee, ...patch };
  if (!hasPeriod(next.type)) {
    next.period = null;
  } else if (next.type === 'lateInterest') {
    next.period ??= 'monthly';
  }
  return next;
};

/** What is sent for a draft: no brand outside cards, no blank description. */
export const normalizeFee = (fee: PaymentFeeDraft, isCard: boolean): PaymentFeeDraft => ({
  type: fee.type,
  valueType: fee.valueType,
  value: fee.value,
  brand: isCard ? fee.brand : null,
  installments: fee.installments,
  period: fee.period,
  description: fee.description?.trim() || null,
});

export const isCompleteFee = (fee: PaymentFeeDraft): fee is PaymentFee => fee.value !== null;

/** Same rule as the API: "other" fees are also told apart by their description. */
const scenarioOf = (fee: PaymentFeeDraft): string =>
  JSON.stringify([
    fee.type,
    fee.valueType,
    fee.brand,
    fee.installments,
    fee.type === 'other' ? (fee.description?.toUpperCase() ?? null) : null,
  ]);

/** The first problem of each (normalized) fee, null when it can be saved. Mirrors the API's rules. */
export const feeIssues = (
  fees: readonly PaymentFeeDraft[],
  maxInstallments: number,
  acceptedBrands: readonly CardBrand[],
): (FeeIssue | null)[] => {
  const seen = new Set<string>();

  return fees.map(fee => {
    const scenario = scenarioOf(fee);
    const duplicated = seen.has(scenario);
    seen.add(scenario);

    if (fee.installments !== null && fee.installments > maxInstallments) {
      return 'installmentsTooHigh';
    }
    if (fee.brand && acceptedBrands.length && !acceptedBrands.includes(fee.brand)) {
      return 'brandNotAccepted';
    }
    if (duplicated) {
      return 'duplicated';
    }
    if (fee.value === null) {
      return 'valueRequired';
    }
    return fee.valueType === 'percentage' && fee.value > 100 ? 'percentageTooHigh' : null;
  });
};
