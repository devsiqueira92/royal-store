import { createFeature, createReducer, on } from '@ngrx/store';
import { FiscalCodes } from '../interfaces/fiscal-code.interface';
import { FiscalCodeActions } from './fiscal-code.actions';

export interface FiscalCodeState {
  codes: FiscalCodes | null;
  isLoading: boolean;
  error: string | null;
}

export const initialFiscalCodeState: FiscalCodeState = {
  codes: null,
  isLoading: false,
  error: null,
};

export const fiscalCodeFeature = createFeature({
  name: 'fiscalCode',
  reducer: createReducer(
    initialFiscalCodeState,
    on(FiscalCodeActions.reload, (state): FiscalCodeState => ({ ...state, isLoading: true, error: null })),
    on(FiscalCodeActions.loadSuccess, (state, { codes }): FiscalCodeState => ({
      ...state,
      codes,
      isLoading: false,
    })),
    on(FiscalCodeActions.loadFailure, (state, { error }): FiscalCodeState => ({
      ...state,
      isLoading: false,
      error,
    })),
  ),
});
