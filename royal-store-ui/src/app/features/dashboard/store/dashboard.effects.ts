import { inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { catchError, map, of, switchMap } from 'rxjs';
import { DashboardService } from '../services/dashboard.service';
import { DashboardActions } from './dashboard.actions';

const toError = (error: HttpErrorResponse): string => error.error?.message ?? 'error.unknowError';

/** `switchMap`: stepping months quickly only keeps the last request. */
export const loadSalesDashboard = createEffect(
  (actions$ = inject(Actions), service = inject(DashboardService)) =>
    actions$.pipe(
      ofType(DashboardActions.loadSalesDashboard),
      switchMap(({ request }) =>
        service.getSales(request).pipe(
          map(dashboard => DashboardActions.loadSalesDashboardSuccess({ dashboard })),
          catchError(error => of(DashboardActions.loadSalesDashboardFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);
