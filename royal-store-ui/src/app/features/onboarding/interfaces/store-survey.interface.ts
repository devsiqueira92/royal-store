/** Answers of the onboarding survey (`api/account/store-survey`). Values are the API's camelCase names. */
export const STORE_SEGMENTS = [
  'clothing',
  'footwear',
  'accessories',
  'kidsWear',
  'lingerie',
  'cosmetics',
  'gifts',
  'other',
] as const;
export type StoreSegment = (typeof STORE_SEGMENTS)[number];

export const INVENTORY_CONTROLS = ['spreadsheet', 'paper', 'managementSystem', 'none'] as const;
export type InventoryControl = (typeof INVENTORY_CONTROLS)[number];

export const ACQUISITION_CHANNELS = ['socialMedia', 'referral', 'google', 'other'] as const;
export type AcquisitionChannel = (typeof ACQUISITION_CHANNELS)[number];

export interface StoreSurvey {
  segment: StoreSegment;
  inventoryControl: InventoryControl;
  usesManagementSystem: boolean;
  currentSystem: string | null;
  acquisitionChannel: AcquisitionChannel;
}
