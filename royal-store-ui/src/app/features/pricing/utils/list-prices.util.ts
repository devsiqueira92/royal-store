import { PriceList } from '@app/features/price-list/interfaces/price-list.interface';
import { applyPercentageRule } from '@app/features/product/utils/product-price-form.util';
import { PricingInput } from '../interfaces/pricing.interface';
import { marginAtPrice } from './pricing.util';

export interface ListPrice {
  list: PriceList;
  price: number;
  margin: number | null;
}

export interface ListPrices {
  /** The default list, then the ones whose percentage is based on it. */
  updated: ListPrice[];
  /** Names of the active lists with no percentage on the default one. */
  untouched: string[];
}

/**
 * What each list charges once `price` is saved on the default one. Mirrors the API
 * (`ProductPriceInputs.ForDefaultListAndRules`), which does the saving; inactive lists are frozen there.
 */
export function pricesByList(price: number, lists: readonly PriceList[], input: PricingInput): ListPrices {
  const defaultList = lists.find(list => list.isDefault);
  if (!defaultList) {
    return { updated: [], untouched: [] };
  }

  const toListPrice = (list: PriceList, listPrice: number): ListPrice => ({
    list,
    price: listPrice,
    margin: marginAtPrice(listPrice, input),
  });
  const result: ListPrices = { updated: [toListPrice(defaultList, price)], untouched: [] };

  for (const list of lists.filter(({ isActive, isDefault }) => isActive && !isDefault)) {
    if (list.basePriceListId === defaultList.id && list.discountPercentage !== null) {
      result.updated.push(toListPrice(list, applyPercentageRule(price, list.discountPercentage)));
    } else {
      result.untouched.push(list.name);
    }
  }
  return result;
}
