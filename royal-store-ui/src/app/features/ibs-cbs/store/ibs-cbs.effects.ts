import { inject } from '@angular/core';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { catchError, exhaustMap, forkJoin, map, mergeMap, of, switchMap } from 'rxjs';
import { IbsCbsService } from '../services/ibs-cbs.service';
import { IbsCbsActions } from './ibs-cbs.actions';

// Failures show their message through the global error interceptor.

/** Together: a rule means nothing on screen without the table its code comes from. */
export const loadIbsCbs = createEffect(
  (actions$ = inject(Actions), service = inject(IbsCbsService)) =>
    actions$.pipe(
      ofType(IbsCbsActions.load),
      switchMap(() =>
        forkJoin({
          csts: service.getCsts(),
          classifications: service.getClassifications(),
          rules: service.getRules(),
        }).pipe(
          map(data => IbsCbsActions.loadSuccess(data)),
          catchError(() => of(IbsCbsActions.loadFailure())),
        ),
      ),
    ),
  { functional: true },
);

export const saveIbsCbsRule = createEffect(
  (actions$ = inject(Actions), service = inject(IbsCbsService)) =>
    actions$.pipe(
      ofType(IbsCbsActions.saveRule),
      exhaustMap(({ id, request }) =>
        (id ? service.updateRule(id, request) : service.createRule(request)).pipe(
          map(rule => IbsCbsActions.saveRuleSuccess({ rule })),
          catchError(() => of(IbsCbsActions.saveRuleFailure())),
        ),
      ),
    ),
  { functional: true },
);

export const deleteIbsCbsRule = createEffect(
  (actions$ = inject(Actions), service = inject(IbsCbsService)) =>
    actions$.pipe(
      ofType(IbsCbsActions.deleteRule),
      mergeMap(({ id }) =>
        service.deleteRule(id).pipe(
          map(() => IbsCbsActions.deleteRuleSuccess({ id })),
          catchError(() => of(IbsCbsActions.deleteRuleFailure())),
        ),
      ),
    ),
  { functional: true },
);
