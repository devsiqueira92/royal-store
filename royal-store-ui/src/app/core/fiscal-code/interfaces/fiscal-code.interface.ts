/** A code of an official fiscal table (CFOP, CSOSN/CST of ICMS, CST of PIS/COFINS). */
export interface FiscalCode {
  code: string;
  description: string;
}

/** The tables the tax forms pick from, already narrowed to the store's regime (CRT). */
export interface FiscalCodes {
  /** Null while the store has not set itself up as issuer: every code is then offered. */
  taxRegime: number | null;
  cfops: FiscalCode[];
  icms: FiscalCode[];
  pisCofins: FiscalCode[];
}

export type FiscalCodeKind = 'cfops' | 'icms' | 'pisCofins';
