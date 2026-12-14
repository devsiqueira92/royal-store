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
  /** The default list, then the ones calculated from it, directly or through other lists. */
  updated: ListPrice[];
  /** Names of the active lists whose rules do not lead to the default one. */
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
  const others = lists.filter(({ isActive, isDefault }) => isActive && !isDefault);

  // Rules chain ("Atacado à vista" from "À vista" from the default): resolved outward from the default.
  const repriced = new Map<string, number>([[defaultList.id, price]]);
  for (let grew = true; grew; ) {
    grew = false;
    for (const list of others) {
      const basePrice = list.basePriceListId ? repriced.get(list.basePriceListId) : undefined;
      if (!repriced.has(list.id) && basePrice !== undefined && list.discountPercentage !== null) {
        repriced.set(list.id, applyPercentageRule(basePrice, list.discountPercentage));
        grew = true;
      }
    }
  }

  const result: ListPrices = { updated: [toListPrice(defaultList, price)], untouched: [] };
  for (const list of others) {
    const listPrice = repriced.get(list.id);
    if (listPrice !== undefined) {
      result.updated.push(toListPrice(list, listPrice));
    } else {
      result.untouched.push(list.name);
    }
  }
  return result;
}
