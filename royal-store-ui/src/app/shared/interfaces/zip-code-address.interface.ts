/** The API's zip code (CEP) lookup. Zip codes covering a whole town come with blank street and neighborhood. */
export interface ZipCodeAddress {
  zipCode: string;
  street: string;
  neighborhood: string;
  city: string;
  state: string;
  ibgeCode: string;
}
