import { createFeature, createReducer, on } from '@ngrx/store';
import { IbsCbsClassification, IbsCbsCst, IbsCbsRule } from '../interfaces/ibs-cbs.interface';
import { IbsCbsActions } from './ibs-cbs.actions';

export interface IbsCbsState {
  csts: IbsCbsCst[];
  classifications: IbsCbsClassification[];
  rules: IbsCbsRule[];
  selectedRule: IbsCbsRule | null;
  /** False until the first answer: an empty list is only then an empty list. */
  isLoaded: boolean;
  isLoading: boolean;
  isSaving: boolean;
}

const initialState: IbsCbsState = {
  csts: [],
  classifications: [],
  rules: [],
  selectedRule: null,
  isLoaded: false,
  isLoading: false,
  isSaving: false,
};

export const ibsCbsFeature = createFeature({
  name: 'ibsCbs',
  reducer: createReducer(
    initialState,
    on(IbsCbsActions.load, (state): IbsCbsState => ({ ...state, isLoading: true })),
    on(IbsCbsActions.loadSuccess, (state, { csts, classifications, rules }): IbsCbsState => ({
      ...state,
      csts,
      classifications,
      rules,
      isLoaded: true,
      isLoading: false,
    })),
    on(IbsCbsActions.loadFailure, (state): IbsCbsState => ({ ...state, isLoading: false })),
    on(IbsCbsActions.selectRule, (state, { rule }): IbsCbsState => ({
      ...state,
      selectedRule: rule,
    })),
    on(IbsCbsActions.saveRule, (state): IbsCbsState => ({ ...state, isSaving: true })),
    on(IbsCbsActions.saveRuleSuccess, (state, { rule }): IbsCbsState => ({
      ...state,
      rules: [...state.rules.filter(({ id }) => id !== rule.id), rule],
      isSaving: false,
    })),
    on(IbsCbsActions.saveRuleFailure, (state): IbsCbsState => ({ ...state, isSaving: false })),
    on(IbsCbsActions.deleteRuleSuccess, (state, { id }): IbsCbsState => ({
      ...state,
      rules: state.rules.filter(rule => rule.id !== id),
    })),
  ),
});
