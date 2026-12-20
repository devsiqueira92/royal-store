import {
  cancelPurchase,
  createPurchase,
  deletePurchase,
  loadPurchase,
  loadPurchases,
  quickCreateProduct,
  receiveAfterSave,
  receivePurchase,
  searchVariants,
  updatePurchase,
} from './purchase.effects';

export const purchaseStore = {
  loadPurchases,
  loadPurchase,
  createPurchase,
  updatePurchase,
  receiveAfterSave,
  receivePurchase,
  cancelPurchase,
  deletePurchase,
  searchVariants,
  quickCreateProduct,
};
