import { createSelector } from '@ngrx/store';
import { fiscalCodeFeature } from './fiscal-code.reducer';

export const { selectCodes, selectIsLoading, selectError } = fiscalCodeFeature;

export const selectHasCodes = createSelector(selectCodes, codes => codes !== null);
