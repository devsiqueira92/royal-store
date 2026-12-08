import { inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { Store } from '@ngrx/store';
import { catchError, filter, map, of, switchMap, withLatestFrom } from 'rxjs';
import { FiscalCodeService } from '../services/fiscal-code.service';
import { FiscalCodeActions } from './fiscal-code.actions';
import { selectCodes, selectIsLoading } from './fiscal-code.selectors';

/** The tables barely change: loaded once per session, unless asked again. */
export const loadFiscalCodesOnce = createEffect(
  (actions$ = inject(Actions), store = inject(Store)) => {
    return actions$.pipe(
      ofType(FiscalCodeActions.load),
      withLatestFrom(store.select(selectCodes), store.select(selectIsLoading)),
      filter(([, codes, isLoading]) => codes === null && !isLoading),
      map(() => FiscalCodeActions.reload()),
    );
  },
  {
    functional: true,
  },
);

export const reloadFiscalCodes = createEffect(
  (actions$ = inject(Actions), service = inject(FiscalCodeService)) => {
    return actions$.pipe(
      ofType(FiscalCodeActions.reload),
      switchMap(() =>
        service.get().pipe(
          map(codes => FiscalCodeActions.loadSuccess({ codes })),
          catchError((error: HttpErrorResponse) =>
            of(FiscalCodeActions.loadFailure({ error: error.error?.message ?? 'error.unknowError' })),
          ),
        ),
      ),
    );
  },
  {
    functional: true,
  },
);
