import { createFeature, createReducer, on } from '@ngrx/store';
import { LoyaltyTier } from '../interfaces/loyalty-tier.interface';
import { Options } from '@app/shared/interceptors/options.interface';
import { LoyaltyTierActions } from './loyalty-tier.actions';

export interface LoyaltyTierState {
  loyaltyTiers: LoyaltyTier[];
  selectedLoyaltyTier: LoyaltyTier | null;
  /** Active tiers for dropdowns; separate from `loyaltyTiers`, which lists every tier. */
  loyaltyTierOptions: Options[];
  isLoading: boolean;
  /** A create or an update is on its way to the API (drives the form's submit spinner). */
  isSaving: boolean;
  error: string | null;
}

export const initialLoyaltyTierState: LoyaltyTierState = {
  loyaltyTiers: [],
  selectedLoyaltyTier: null,
  loyaltyTierOptions: [],
  isLoading: false,
  isSaving: false,
  error: null,
};

const upsert = (
  state: LoyaltyTierState,
  loyaltyTier: LoyaltyTier,
): LoyaltyTierState => {
  const exists = state.loyaltyTiers.some(t => t.id === loyaltyTier.id);
  return {
    ...state,
    loyaltyTiers: exists
      ? state.loyaltyTiers.map(t => (t.id === loyaltyTier.id ? loyaltyTier : t))
      : [...state.loyaltyTiers, loyaltyTier],
    selectedLoyaltyTier:
      state.selectedLoyaltyTier?.id === loyaltyTier.id
        ? loyaltyTier
        : state.selectedLoyaltyTier,
    isLoading: false,
    isSaving: false,
  };
};

const setActive = (
  state: LoyaltyTierState,
  id: string,
  isActive: boolean,
): LoyaltyTierState => ({
  ...state,
  loyaltyTiers: state.loyaltyTiers.map(t =>
    t.id === id ? { ...t, isActive } : t,
  ),
  selectedLoyaltyTier:
    state.selectedLoyaltyTier?.id === id
      ? { ...state.selectedLoyaltyTier, isActive }
      : state.selectedLoyaltyTier,
  isLoading: false,
});

export const loyaltyTierFeature = createFeature({
  name: 'loyaltyTier',
  reducer: createReducer(
    initialLoyaltyTierState,
    // Kept off `isLoading`: that flag drives the tier screens, a dropdown filling in must not.
    on(
      LoyaltyTierActions.loadLoyaltyTierOptionsSuccess,
      (state, { options }): LoyaltyTierState => ({
        ...state,
        loyaltyTierOptions: options,
      }),
    ),
    on(
      LoyaltyTierActions.loadLoyaltyTierOptionsFailure,
      (state, { error }): LoyaltyTierState => ({
        ...state,
        loyaltyTierOptions: [],
        error,
      }),
    ),
    on(
      LoyaltyTierActions.loadLoyaltyTiers,
      LoyaltyTierActions.loadLoyaltyTier,
      LoyaltyTierActions.deleteLoyaltyTier,
      LoyaltyTierActions.activateLoyaltyTier,
      LoyaltyTierActions.deactivateLoyaltyTier,
      (state): LoyaltyTierState => ({
        ...state,
        isLoading: true,
        error: null,
      }),
    ),
    on(
      LoyaltyTierActions.loadLoyaltyTiersFailure,
      LoyaltyTierActions.loadLoyaltyTierFailure,
      LoyaltyTierActions.deleteLoyaltyTierFailure,
      LoyaltyTierActions.activateLoyaltyTierFailure,
      LoyaltyTierActions.deactivateLoyaltyTierFailure,
      (state, { error }): LoyaltyTierState => ({
        ...state,
        isLoading: false,
        error,
      }),
    ),
    on(
      LoyaltyTierActions.createLoyaltyTier,
      LoyaltyTierActions.updateLoyaltyTier,
      (state): LoyaltyTierState => ({
        ...state,
        isLoading: true,
        isSaving: true,
        error: null,
      }),
    ),
    on(
      LoyaltyTierActions.createLoyaltyTierFailure,
      LoyaltyTierActions.updateLoyaltyTierFailure,
      (state, { error }): LoyaltyTierState => ({
        ...state,
        isLoading: false,
        isSaving: false,
        error,
      }),
    ),
    on(
      LoyaltyTierActions.loadLoyaltyTiersSuccess,
      (state, { loyaltyTiers }): LoyaltyTierState => ({
        ...state,
        loyaltyTiers,
        isLoading: false,
      }),
    ),
    on(
      LoyaltyTierActions.loadLoyaltyTierSuccess,
      (state, { loyaltyTier }): LoyaltyTierState => ({
        ...state,
        selectedLoyaltyTier: loyaltyTier,
        isLoading: false,
      }),
    ),
    on(
      LoyaltyTierActions.createLoyaltyTierSuccess,
      LoyaltyTierActions.updateLoyaltyTierSuccess,
      (state, { loyaltyTier }) => upsert(state, loyaltyTier),
    ),
    on(
      LoyaltyTierActions.deleteLoyaltyTierSuccess,
      (state, { id }): LoyaltyTierState => ({
        ...state,
        loyaltyTiers: state.loyaltyTiers.filter(t => t.id !== id),
        selectedLoyaltyTier:
          state.selectedLoyaltyTier?.id === id
            ? null
            : state.selectedLoyaltyTier,
        isLoading: false,
      }),
    ),
    on(LoyaltyTierActions.activateLoyaltyTierSuccess, (state, { id }) =>
      setActive(state, id, true),
    ),
    on(LoyaltyTierActions.deactivateLoyaltyTierSuccess, (state, { id }) =>
      setActive(state, id, false),
    ),
    on(
      LoyaltyTierActions.clearSelectedLoyaltyTier,
      (state): LoyaltyTierState => ({
        ...state,
        selectedLoyaltyTier: null,
      }),
    ),
  ),
});
