import { ContactConsentRequest } from './contact-consent.interface';
import { CustomerAddressChangeRequest } from './customer-address-request.interface';

export interface UpdateCustomerRequest {
  name: string;
  phone?: string | null;
  birthDate?: string | null;
  loyaltyTierId?: string | null;
  // Addresses left out stay as they are on the API.
  addresses?: CustomerAddressChangeRequest[];
  contactConsent?: ContactConsentRequest;
}
