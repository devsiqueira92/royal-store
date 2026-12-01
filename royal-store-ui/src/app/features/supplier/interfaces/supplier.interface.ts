import { FormControl } from '@angular/forms';

export interface Supplier {
  id: string;
  tenantId: string;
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
  isActive: boolean;
}

export interface SupplierFormControls {
  /** Null while creating; the edited supplier otherwise. */
  id: FormControl<string | null>;
  name: FormControl<string | null>;
  cnpj: FormControl<string | null>;
  phone: FormControl<string | null>;
  zipCode: FormControl<string | null>;
  street: FormControl<string | null>;
  number: FormControl<string | null>;
  neighborhood: FormControl<string | null>;
  city: FormControl<string | null>;
  state: FormControl<string | null>;
  complement: FormControl<string | null>;
}
