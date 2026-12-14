import { loyaltyTierFeature } from './loyalty-tier.reducer';

export const {
  selectLoyaltyTiers,
  selectSelectedLoyaltyTier,
  selectLoyaltyTierOptions,
  selectIsLoading,
  selectIsSaving,
  selectError,
} = loyaltyTierFeature;
