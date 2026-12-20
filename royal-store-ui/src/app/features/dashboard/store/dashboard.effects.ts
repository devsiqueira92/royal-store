import { inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { catchError, map, of, switchMap } from 'rxjs';
import { DashboardService } from '../services/dashboard.service';
import { DashboardActions } from './dashboard.actions';

/** Home cards' windows: payables due within a week, products idle for a month. */
export const UPCOMING_EXPENSES_DAYS = 7;
export const STAGNANT_PRODUCTS_DAYS = 30;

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

/** Same period as the sales figures; `switchMap` keeps only the last month asked for. */
export const loadPurchasesDashboard = createEffect(
  (actions$ = inject(Actions), service = inject(DashboardService)) =>
    actions$.pipe(
      ofType(DashboardActions.loadPurchasesDashboard),
      switchMap(({ request }) =>
        service.getPurchases(request).pipe(
          map(dashboard => DashboardActions.loadPurchasesDashboardSuccess({ dashboard })),
          catchError(error => of(DashboardActions.loadPurchasesDashboardFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

export const loadUpcomingExpenses = createEffect(
  (actions$ = inject(Actions), service = inject(DashboardService)) =>
    actions$.pipe(
      ofType(DashboardActions.loadUpcomingExpenses),
      switchMap(() =>
        service.getUpcomingExpenses(UPCOMING_EXPENSES_DAYS).pipe(
          map(upcoming => DashboardActions.loadUpcomingExpensesSuccess({ upcoming })),
          catchError(error => of(DashboardActions.loadUpcomingExpensesFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

export const loadSetupChecklist = createEffect(
  (actions$ = inject(Actions), service = inject(DashboardService)) =>
    actions$.pipe(
      ofType(DashboardActions.loadSetupChecklist),
      switchMap(() =>
        service.getSetupChecklist().pipe(
          map(checklist => DashboardActions.loadSetupChecklistSuccess({ checklist })),
          catchError(error => of(DashboardActions.loadSetupChecklistFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

export const loadStagnantProducts = createEffect(
  (actions$ = inject(Actions), service = inject(DashboardService)) =>
    actions$.pipe(
      ofType(DashboardActions.loadStagnantProducts),
      switchMap(() =>
        service.getStagnantProducts(STAGNANT_PRODUCTS_DAYS).pipe(
          map(stagnant => DashboardActions.loadStagnantProductsSuccess({ stagnant })),
          catchError(error => of(DashboardActions.loadStagnantProductsFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

export const loadAtRiskCustomers = createEffect(
  (actions$ = inject(Actions), service = inject(DashboardService)) =>
    actions$.pipe(
      ofType(DashboardActions.loadAtRiskCustomers),
      switchMap(() =>
        service.getAtRiskCustomers().pipe(
          map(atRisk => DashboardActions.loadAtRiskCustomersSuccess({ atRisk })),
          catchError(error => of(DashboardActions.loadAtRiskCustomersFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);
