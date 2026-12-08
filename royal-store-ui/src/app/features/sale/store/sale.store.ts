import {
  loadPosProducts,
  loadSales,
  loadSaleDetails,
  loadSaleReceipt,
  registerSale,
  loadPriceListOptions,
  refreshCashShiftAfterSale,
  reissueInvoice,
  reloadAfterReissue,
} from './sale.effects';

export const saleStore = {
  loadPosProducts,
  loadSales,
  loadSaleDetails,
  loadSaleReceipt,
  registerSale,
  loadPriceListOptions,
  refreshCashShiftAfterSale,
  reissueInvoice,
  reloadAfterReissue,
};
