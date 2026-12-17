import { inject, Injectable } from '@angular/core';
import { Actions, ofType } from '@ngrx/effects';
import { Store } from '@ngrx/store';
import { map } from 'rxjs';
import { Receivable, ReceivableQuery, ReceiveReceivableRequest } from '../interfaces/receivable.interface';
import { ReceivableActions } from '../store/receivable.actions';
import {
  selectIsLoading,
  selectIsSaving,
  selectItems,
  selectQuery,
  selectSelected,
  selectSummary,
  selectTotalCount,
} from '../store/receivable.selectors';

@Injectable({
  providedIn: 'root',
})
export class ReceivableFacade {
  private readonly store = inject(Store);
  private readonly actions$ = inject(Actions);

  readonly query$ = this.store.select(selectQuery);
  readonly items$ = this.store.select(selectItems);
  readonly summary$ = this.store.select(selectSummary);
  readonly totalCount$ = this.store.select(selectTotalCount);
  readonly selected$ = this.store.select(selectSelected);
  readonly isLoading$ = this.store.select(selectIsLoading);
  readonly isSaving$ = this.store.select(selectIsSaving);

  /** Emits once the API accepted a receipt. */
  readonly received$ = this.actions$.pipe(
    ofType(ReceivableActions.receiveSuccess),
    map(({ id }) => id),
  );

  loadPage(query: ReceivableQuery): void {
    this.store.dispatch(ReceivableActions.loadPage({ query }));
  }

  select(receivable: Receivable): void {
    this.store.dispatch(ReceivableActions.selectReceivable({ receivable }));
  }

  clearSelected(): void {
    this.store.dispatch(ReceivableActions.clearSelectedReceivable());
  }

  receive(id: string, request: ReceiveReceivableRequest): void {
    this.store.dispatch(ReceivableActions.receive({ id, request }));
  }

  reverse(id: string): void {
    this.store.dispatch(ReceivableActions.reverse({ id }));
  }
}
