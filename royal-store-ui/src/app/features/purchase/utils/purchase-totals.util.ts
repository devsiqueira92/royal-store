/** Rounds to cents, halves away from zero, as the API (`MidpointRounding.AwayFromZero`). */
export const roundMoney = (value: number): number =>
  Math.sign(value) * Math.round((Math.abs(value) + Number.EPSILON) * 100) / 100;

/** Quantity × unit cost, in cents: `PurchaseItem.LineTotal`. */
export const lineTotal = (quantity: number, unitCost: number): number => roundMoney(quantity * unitCost);

export interface PurchaseTotals {
  subtotal: number;
  freight: number;
  discount: number;
  /** Subtotal + freight − discount: `Purchase.Total`. */
  total: number;
}

export const purchaseTotals = (
  items: readonly { quantity: number | null; unitCost: number | null }[],
  freight: number | null,
  discount: number | null,
): PurchaseTotals => {
  const subtotal = roundMoney(items.reduce((sum, item) => sum + lineTotal(item.quantity ?? 0, item.unitCost ?? 0), 0));
  const safeFreight = freight ?? 0;
  const safeDiscount = discount ?? 0;
  return {
    subtotal,
    freight: safeFreight,
    discount: safeDiscount,
    total: roundMoney(subtotal + safeFreight - safeDiscount),
  };
};
