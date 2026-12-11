import { DocumentType } from '../../../shared/interfaces/document-type.enum';

export interface RegisterRequest {
  email: string;
  document: string;
  documentType: DocumentType;
  storeName: string;
  password: string;
  /** Version of the consent text the user accepted (LGPD). */
  contactConsentVersion: number;
}
