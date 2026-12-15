import { CustomerPurchaseHistory } from '../interfaces/customer-purchase.interface';
import { PaymentMethodType } from '@app/shared/enum/payment-method-type.enum';
import {
  selectCustomerRfm,
  selectRecentPurchaseRows,
  selectRfmScores,
} from './customer.selectors';

const history: CustomerPurchaseHistory = {
  rfm: {
    firstPurchaseAt: '2026-01-10T12:00:00Z',
    lastPurchaseAt: '2026-12-04T12:00:00Z',
    daysSinceLastPurchase: 10,
    purchaseCount: 3,
    totalSpent: 180,
    averageTicket: 60,
    purchasesLast12Months: 2,
    spentLast12Months: 150,
    recencyScore: 5,
    frequencyScore: 2,
    monetaryScore: 3,
    segment: 'regular',
  },
  recentPurchases: [
    {
      saleId: 's1',
      soldAt: '2026-12-04T12:00:00Z',
      totalAmount: 100,
      items: [
        { productName: 'Camiseta', quantity: 2, totalPrice: 60 },
        { productName: 'Calça', quantity: 1, totalPrice: 30 },
        { productName: 'Meia', quantity: 3, totalPrice: 10 },
      ],
      payments: [
        { name: 'Pix', paymentMethod: PaymentMethodType.PixDynamic, amount: 100 },
      ],
    },
  ],
};

describe('customer purchase selectors', () => {
  it('reads the rfm summary, or null before loading', () => {
    expect(selectCustomerRfm.projector(history)).toBe(history.rfm);
    expect(selectCustomerRfm.projector(null)).toBeNull();
  });

  it('lists the three scores in R, F, M order', () => {
    expect(selectRfmScores.projector(history.rfm)).toEqual([
      { key: 'recency', score: 5 },
      { key: 'frequency', score: 2 },
      { key: 'monetary', score: 3 },
    ]);
    expect(selectRfmScores.projector(null)).toEqual([]);
  });

  it('folds products into a summary and counts the rest', () => {
    const [row] = selectRecentPurchaseRows.projector(history);

    expect(row.productsSummary).toBe('2× Camiseta, 1× Calça');
    expect(row.moreProducts).toBe(1);
    expect(row.payments).toEqual(history.recentPurchases[0].payments);
    expect(selectRecentPurchaseRows.projector(null)).toEqual([]);
  });
});
