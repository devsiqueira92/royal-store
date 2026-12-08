/** Código de Regime Tributário (CRT), as the API numbers it. */
export enum TaxRegime {
  SimplesNacional = 1,
  SimplesNacionalExcessoSublimite = 2,
  Normal = 3,
  Mei = 4,
}

export enum FiscalEnvironment {
  Homologation = 1,
  Production = 2,
}

export interface FiscalIssuerAddress {
  zipCode: string;
  street: string;
  number: string;
  complement: string | null;
  district: string;
  city: string;
  state: string;
}

/** The store as NFC-e issuer. Never carries the certificate or the provider tokens. */
export interface FiscalIssuer {
  legalName: string;
  tradeName: string;
  cnpj: string;
  stateRegistration: string;
  address: FiscalIssuerAddress;
  taxRegime: TaxRegime;
  environment: FiscalEnvironment;
  nfceSeries: number;
  registeredAtProvider: boolean;
  canIssue: boolean;
  /** `yyyy-MM-dd`; null while unknown. */
  certificateExpiresOn: string | null;
}

/** Certificate and CSC are optional on updates: left null, the provider keeps the ones it has. */
export interface SaveFiscalIssuerRequest {
  legalName: string;
  tradeName: string | null;
  cnpj: string;
  stateRegistration: string;
  address: FiscalIssuerAddress;
  taxRegime: TaxRegime;
  environment: FiscalEnvironment;
  nfceSeries: number;
  /** Base64 of the A1 `.pfx`, without the data-URL prefix. */
  certificateBase64: string | null;
  certificatePassword: string | null;
  csc: string | null;
  cscId: number | null;
}

/** The `.pfx` as read in the browser. */
export interface CertificateFile {
  name: string;
  base64: string;
}
