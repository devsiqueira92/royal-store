import { createSelector } from '@ngrx/store';
import { customerFeature } from './customer.reducer';
import {
  CustomerPurchase,
  CustomerPurchaseRow,
  RfmScoreView,
  RfmSegment,
} from '../interfaces/customer-purchase.interface';

export const {
  selectCustomers,
  selectSelectedCustomer,
  selectCashbackHistory,
  selectCashbackBalance,
  selectContactTerms,
  selectIsLoading,
  selectIsLoadingHistory,
  selectIsLoadingBalance,
  selectPurchaseHistory,
  selectIsLoadingPurchases,
  selectIsSaving,
  selectSearchResults,
  selectIsSearching,
  selectError,
} = customerFeature;

/** Products named on a purchase row before "+N". */
export const PURCHASE_ROW_PRODUCTS = 2;

export const selectCustomerRfm = createSelector(
  selectPurchaseHistory,
  history => history?.rfm ?? null,
);

/** Segment only, for the checkout picker. */
export const selectCustomerSegment = createSelector(
  selectCustomerRfm,
  (rfm): RfmSegment | null => rfm?.segment ?? null,
);

export const selectRfmScores = createSelector(
  selectCustomerRfm,
  (rfm): RfmScoreView[] =>
    rfm
      ? [
          { key: 'recency', score: rfm.recencyScore },
          { key: 'frequency', score: rfm.frequencyScore },
          { key: 'monetary', score: rfm.monetaryScore },
        ]
      : [],
);

const toPurchaseRow = (purchase: CustomerPurchase): CustomerPurchaseRow => ({
  saleId: purchase.saleId,
  soldAt: purchase.soldAt,
  totalAmount: purchase.totalAmount,
  productsSummary: purchase.items
    .slice(0, PURCHASE_ROW_PRODUCTS)
    .map(item => `${item.quantity}× ${item.productName}`)
    .join(', '),
  moreProducts: Math.max(0, purchase.items.length - PURCHASE_ROW_PRODUCTS),
  payments: purchase.payments,
});

export const selectRecentPurchaseRows = createSelector(
  selectPurchaseHistory,
  (history): CustomerPurchaseRow[] =>
    history?.recentPurchases.map(toPurchaseRow) ?? [],
);
