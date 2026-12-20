import { lineTotal, purchaseTotals, roundMoney } from './purchase-totals.util';

describe('purchase totals', () => {
  it('rounds halves away from zero, like the API', () => {
    expect(roundMoney(0.125)).toBe(0.13);
    expect(roundMoney(1.005)).toBe(1.01);
    expect(roundMoney(-0.125)).toBe(-0.13);
  });

  it('rounds each line before adding them up', () => {
    expect(lineTotal(3, 0.3333)).toBe(1);
    const totals = purchaseTotals(
      [
        { quantity: 3, unitCost: 0.3333 },
        { quantity: 2, unitCost: 10.125 },
      ],
      5,
      1.25,
    );
    expect(totals.subtotal).toBe(21.25);
    expect(totals.total).toBe(25);
  });

  it('treats empty fields as zero', () => {
    expect(purchaseTotals([{ quantity: null, unitCost: 10 }], null, null)).toEqual({
      subtotal: 0,
      freight: 0,
      discount: 0,
      total: 0,
    });
  });
});
