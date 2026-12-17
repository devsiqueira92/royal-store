import { inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { Store } from '@ngrx/store';
import { catchError, concatMap, filter, map, of, switchMap, withLatestFrom } from 'rxjs';
import { ReceivableService } from '../services/receivable.service';
import { ReceivableActions } from './receivable.actions';
import { selectQuery } from './receivable.selectors';

const toError = (error: HttpErrorResponse): string => error.error?.message ?? 'error.unknowError';

export const loadPage = createEffect(
  (actions$ = inject(Actions), service = inject(ReceivableService)) =>
    actions$.pipe(
      ofType(ReceivableActions.loadPage),
      switchMap(({ query }) =>
        service.getPage(query).pipe(
          map(page => ReceivableActions.loadPageSuccess({ page })),
          catchError(error => of(ReceivableActions.loadPageFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

export const receive = createEffect(
  (actions$ = inject(Actions), service = inject(ReceivableService)) =>
    actions$.pipe(
      ofType(ReceivableActions.receive),
      concatMap(({ id, request }) =>
        service.receive(id, request).pipe(
          map(() => ReceivableActions.receiveSuccess({ id })),
          catchError(error => of(ReceivableActions.receiveFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

export const reverse = createEffect(
  (actions$ = inject(Actions), service = inject(ReceivableService)) =>
    actions$.pipe(
      ofType(ReceivableActions.reverse),
      concatMap(({ id }) =>
        service.reverse(id).pipe(
          map(() => ReceivableActions.reverseSuccess({ id })),
          catchError(error => of(ReceivableActions.reverseFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

/** A receipt moves the installment between filters and changes the summary: the page on screen is reloaded. */
export const reloadAfterWrite = createEffect(
  (actions$ = inject(Actions), store = inject(Store)) =>
    actions$.pipe(
      ofType(ReceivableActions.receiveSuccess, ReceivableActions.reverseSuccess),
      withLatestFrom(store.select(selectQuery)),
      filter(([, query]) => !!query),
      map(([, query]) => ReceivableActions.loadPage({ query: query! })),
    ),
  { functional: true },
);
