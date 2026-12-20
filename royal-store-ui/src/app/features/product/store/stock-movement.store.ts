import { adjustStock, loadCostHistory, loadMovements, reloadAfterAdjust } from './stock-movement.effects';

export const stockMovementStore = {
  loadMovements,
  loadCostHistory,
  adjustStock,
  reloadAfterAdjust,
};
