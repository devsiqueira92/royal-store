/**
 * Kind of payment of a catalog entry (`PaymentMethodType` on the API, a number
 * in JSON). Values equal the fiscal codes. Several entries may share a kind; the
 * entry's own `name` tells them apart. Shown to
 * the user through the `paymentMethodType.<Name>` translation key — see
 * `paymentMethodTypeKey` / the `paymentMethodType` pipe.
 */
export enum PaymentMethodType {
  Cash = 1,
  CreditCard = 3,
  DebitCard = 4,
  StoreCard = 5,
  GiftCard = 12,
  BankSlip = 15,
  PixDynamic = 17,
  CashbackOrLoyalty = 19,
  PixStatic = 20,
  StoreCredit = 21,
  Other = 99,
}

/** Translation key of a payment method (`paymentMethodType.PixDynamic`); `paymentMethodType.Unknown` when missing. */
export function paymentMethodTypeKey(
  type: PaymentMethodType | null | undefined,
): string {
  return `paymentMethodType.${paymentMethodTypeName(type)}`;
}

/** Translation key of what a payment method is and how it works (`paymentMethodTypeDescription.PixDynamic`). */
export function paymentMethodTypeDescriptionKey(
  type: PaymentMethodType | null | undefined,
): string {
  return `paymentMethodTypeDescription.${paymentMethodTypeName(type)}`;
}

function paymentMethodTypeName(type: PaymentMethodType | null | undefined): string {
  return (type == null ? undefined : PaymentMethodType[type]) ?? 'Unknown';
}
