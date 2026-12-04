import { inject, Injectable } from '@angular/core';
import { Actions, ofType } from '@ngrx/effects';
import { Store } from '@ngrx/store';
import { IbsCbsRule, IbsCbsRuleRequest } from '../interfaces/ibs-cbs.interface';
import { IbsCbsActions } from '../store/ibs-cbs.actions';
import {
  selectClassifications,
  selectCsts,
  selectIsLoaded,
  selectIsLoading,
  selectIsSaving,
  selectRules,
  selectSelectedRule,
} from '../store/ibs-cbs.selectors';

@Injectable({ providedIn: 'root' })
export class IbsCbsFacade {
  private readonly store = inject(Store);

  readonly csts = this.store.selectSignal(selectCsts);
  readonly classifications = this.store.selectSignal(selectClassifications);
  readonly rules = this.store.selectSignal(selectRules);
  readonly selectedRule = this.store.selectSignal(selectSelectedRule);
  readonly isLoaded = this.store.selectSignal(selectIsLoaded);
  readonly isLoading = this.store.selectSignal(selectIsLoading);
  readonly isSaving = this.store.selectSignal(selectIsSaving);

  readonly saved$ = inject(Actions).pipe(ofType(IbsCbsActions.saveRuleSuccess));

  load(): void {
    this.store.dispatch(IbsCbsActions.load());
  }

  selectRule(rule: IbsCbsRule | null): void {
    this.store.dispatch(IbsCbsActions.selectRule({ rule }));
  }

  saveRule(id: string | null, request: IbsCbsRuleRequest): void {
    this.store.dispatch(IbsCbsActions.saveRule({ id, request }));
  }

  deleteRule(id: string): void {
    this.store.dispatch(IbsCbsActions.deleteRule({ id }));
  }
}
