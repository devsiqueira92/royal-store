import {
  loadProducts,
  loadLabelProducts,
  loadProductsSummary,
  loadProduct,
  createProduct,
  saveProductEdit,
  disableProduct,
  enableProduct,
  deleteProduct,
  removeProductVariant,
} from './product.effects';
import { createService, saveServiceEdit } from './service.effects';

export const productStore = {
  loadProducts,
  loadLabelProducts,
  loadProductsSummary,
  loadProduct,
  createProduct,
  saveProductEdit,
  disableProduct,
  enableProduct,
  deleteProduct,
  removeProductVariant,
  createService,
  saveServiceEdit,
};
