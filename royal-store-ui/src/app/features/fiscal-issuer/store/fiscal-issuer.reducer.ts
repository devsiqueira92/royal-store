import { createFeature, createReducer, on } from '@ngrx/store';
import { FiscalIssuer } from '../interfaces/fiscal-issuer.interface';
import { FiscalIssuerActions } from './fiscal-issuer.actions';

export interface FiscalIssuerState {
  issuer: FiscalIssuer | null;
  /** False until the first answer: a null issuer is only then "not set up". */
  isLoaded: boolean;
  isLoading: boolean;
  isSaving: boolean;
}

const initialState: FiscalIssuerState = {
  issuer: null,
  isLoaded: false,
  isLoading: false,
  isSaving: false,
};

export const fiscalIssuerFeature = createFeature({
  name: 'fiscalIssuer',
  reducer: createReducer(
    initialState,
    on(FiscalIssuerActions.load, (state): FiscalIssuerState => ({ ...state, isLoading: true })),
    on(FiscalIssuerActions.loadSuccess, (state, { issuer }): FiscalIssuerState => ({
      ...state,
      issuer,
      isLoaded: true,
      isLoading: false,
    })),
    on(FiscalIssuerActions.loadFailure, (state): FiscalIssuerState => ({ ...state, isLoading: false })),
    on(FiscalIssuerActions.save, (state): FiscalIssuerState => ({ ...state, isSaving: true })),
    on(FiscalIssuerActions.saveSuccess, (state, { issuer }): FiscalIssuerState => ({
      ...state,
      issuer,
      isSaving: false,
    })),
    on(FiscalIssuerActions.saveFailure, (state): FiscalIssuerState => ({ ...state, isSaving: false })),
  ),
});
