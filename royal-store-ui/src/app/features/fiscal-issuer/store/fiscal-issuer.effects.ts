import { FiscalCodeActions } from '@app/core/fiscal-code/store/fiscal-code.actions';
import { inject } from '@angular/core';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { catchError, exhaustMap, map, of, switchMap } from 'rxjs';
import { FiscalIssuerService } from '../services/fiscal-issuer.service';
import { FiscalIssuerActions } from './fiscal-issuer.actions';

// Failures show their message through the global error interceptor.

export const loadFiscalIssuer = createEffect(
  (actions$ = inject(Actions), service = inject(FiscalIssuerService)) =>
    actions$.pipe(
      ofType(FiscalIssuerActions.load),
      switchMap(() =>
        service.get().pipe(
          map(issuer => FiscalIssuerActions.loadSuccess({ issuer })),
          catchError(() => of(FiscalIssuerActions.loadFailure())),
        ),
      ),
    ),
  { functional: true },
);

export const saveFiscalIssuer = createEffect(
  (actions$ = inject(Actions), service = inject(FiscalIssuerService)) =>
    actions$.pipe(
      ofType(FiscalIssuerActions.save),
      exhaustMap(({ request }) =>
        service.save(request).pipe(
          map(issuer => FiscalIssuerActions.saveSuccess({ issuer })),
          catchError(() => of(FiscalIssuerActions.saveFailure())),
        ),
      ),
    ),
  { functional: true },
);

/** A new regime (CRT) changes which ICMS and PIS/COFINS codes the tax forms offer. */
export const reloadFiscalCodesAfterSave = createEffect(
  (actions$ = inject(Actions)) =>
    actions$.pipe(
      ofType(FiscalIssuerActions.saveSuccess),
      map(() => FiscalCodeActions.reload()),
    ),
  { functional: true },
);
