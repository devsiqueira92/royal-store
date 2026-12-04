/** `/customers?customer={id}` opens that customer's details. */
export const CUSTOMER_PARAM = 'customer';

/** How another screen links to a customer. Apart from the page, so linking does not load it. */
export const customerLink = (id: string) => ({
  commands: ['/customers'],
  queryParams: { [CUSTOMER_PARAM]: id },
});
