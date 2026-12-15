/** `/products?filter=stagnant` opens the products list filtered to stagnant products. */
export const PRODUCT_FILTER_PARAM = 'filter';
export const STAGNANT_FILTER = 'stagnant';

/** How another screen links to the stagnant products. Apart from the page, so linking does not load it. */
export const stagnantProductsLink = {
  commands: ['/products'],
  queryParams: { [PRODUCT_FILTER_PARAM]: STAGNANT_FILTER },
} as const;
