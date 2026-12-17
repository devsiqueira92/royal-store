import { createSelector } from '@ngrx/store';
import { receivableFeature } from './receivable.reducer';

export const {
  selectQuery,
  selectPage,
  selectSelected,
  selectIsLoading,
  selectIsSaving,
  selectError,
} = receivableFeature;

export const selectItems = createSelector(selectPage, page => page?.items ?? []);
export const selectSummary = createSelector(selectPage, page => page?.summary ?? null);
export const selectTotalCount = createSelector(selectPage, page => page?.totalCount ?? 0);
