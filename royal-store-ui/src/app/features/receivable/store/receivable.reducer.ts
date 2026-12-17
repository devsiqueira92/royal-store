import { createFeature, createReducer, on } from '@ngrx/store';
import { Receivable, ReceivablePage, ReceivableQuery } from '../interfaces/receivable.interface';
import { ReceivableActions } from './receivable.actions';

export const DEFAULT_RECEIVABLE_PAGE_SIZE = 25;

export interface ReceivableState {
  /** What the page in state was fetched with; null until the screen first loads. */
  query: ReceivableQuery | null;
  page: ReceivablePage | null;
  selected: Receivable | null;
  isLoading: boolean;
  /** Apart from `isLoading`, so the list is not blanked while a receipt is saved. */
  isSaving: boolean;
  error: string | null;
}

export const initialReceivableState: ReceivableState = {
  query: null,
  page: null,
  selected: null,
  isLoading: false,
  isSaving: false,
  error: null,
};

export const receivableFeature = createFeature({
  name: 'receivable',
  reducer: createReducer(
    initialReceivableState,
    on(ReceivableActions.loadPage, (state, { query }): ReceivableState => ({
      ...state,
      query,
      isLoading: true,
      error: null,
    })),
    on(ReceivableActions.loadPageSuccess, (state, { page }): ReceivableState => ({
      ...state,
      page,
      isLoading: false,
    })),
    on(ReceivableActions.loadPageFailure, (state, { error }): ReceivableState => ({
      ...state,
      isLoading: false,
      error,
    })),
    on(ReceivableActions.selectReceivable, (state, { receivable }): ReceivableState => ({
      ...state,
      selected: receivable,
    })),
    on(ReceivableActions.clearSelectedReceivable, (state): ReceivableState => ({ ...state, selected: null })),
    on(ReceivableActions.receive, ReceivableActions.reverse, (state): ReceivableState => ({
      ...state,
      isSaving: true,
      error: null,
    })),
    on(ReceivableActions.receiveSuccess, ReceivableActions.reverseSuccess, (state): ReceivableState => ({
      ...state,
      isSaving: false,
    })),
    on(ReceivableActions.receiveFailure, ReceivableActions.reverseFailure, (state, { error }): ReceivableState => ({
      ...state,
      isSaving: false,
      error,
    })),
  ),
});
