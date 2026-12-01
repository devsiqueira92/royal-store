export interface SupplierRequest {
  name: string;
  cnpj: string | null;
  phone: string | null;
  zipCode: string | null;
  street: string | null;
  number: string | null;
  neighborhood: string | null;
  city: string | null;
  state: string | null;
  complement: string | null;
}
