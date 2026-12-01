/**
 * Payment method of a catalog entry (`PaymentMethodType` on the API, a number
 * in JSON). Values equal the fiscal code each method is seeded with. Shown to
 * the user through the `paymentMethodType.<Name>` translation key — see
 * `paymentMethodTypeKey` / the `paymentMethodType` pipe.
 */
export enum PaymentMethodType {
  Cash = 1,
  CreditCard = 3,
  DebitCard = 4,
  StoreCard = 5,
  GiftCard = 12,
  PixDynamic = 17,
  CashbackOrLoyalty = 19,
  PixStatic = 20,
  StoreCredit = 21,
}

/** Translation key of a payment method (`paymentMethodType.PixDynamic`); `paymentMethodType.Unknown` when missing. */
export function paymentMethodTypeKey(
  type: PaymentMethodType | null | undefined,
): string {
  const name = type == null ? undefined : PaymentMethodType[type];
  return `paymentMethodType.${name ?? 'Unknown'}`;
}
