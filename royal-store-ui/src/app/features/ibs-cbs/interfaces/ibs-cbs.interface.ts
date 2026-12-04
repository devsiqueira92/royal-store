/** What is being done with the goods. The same product is taxed differently in each. */
export const FISCAL_OPERATIONS = ['sale', 'saleReturn', 'gift', 'transfer'] as const;
export type FiscalOperation = (typeof FISCAL_OPERATIONS)[number];

/** Official CST of IBS/CBS, in force today. */
export interface IbsCbsCst {
  code: string;
  description: string;
}

/** Official `cClassTrib`, in force today. Its first three digits are the CST. */
export interface IbsCbsClassification {
  code: string;
  cstCode: string;
  name: string;
  description: string;
  ibsReduction: number;
  cbsReduction: number;
  legalReference: string | null;
  /** `yyyy-MM-dd`; null while there is no end. */
  effectiveEnd: string | null;
}

export interface IbsCbsRuleRequest {
  operation: FiscalOperation;
  /** Null: any tax profile. */
  taxProfileTemplateId: string | null;
  /** 2 to 8 digits, the beginning of the NCM. Null: any. */
  ncmPrefix: string | null;
  /** The `cClassTrib`. */
  classificationCode: string;
}

/** Which `cClassTrib` the store uses in an operation. */
export interface IbsCbsRule extends IbsCbsRuleRequest {
  id: string;
}
