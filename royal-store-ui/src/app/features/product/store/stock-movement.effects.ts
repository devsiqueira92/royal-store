import { inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { Store } from '@ngrx/store';
import { catchError, concatMap, filter, map, of, switchMap, withLatestFrom } from 'rxjs';
import { StockMovementService } from '../services/stock-movement.service';
import { StockMovementActions } from './stock-movement.actions';
import { selectList } from './stock-movement.selectors';

const toError = (error: HttpErrorResponse): string => error.error?.message ?? 'error.unknowError';

/** First page and next pages of a product's history; a next page needs a pending cursor (the reducer checks). */
export const loadMovements = createEffect(
  (actions$ = inject(Actions), store = inject(Store), service = inject(StockMovementService)) =>
    actions$.pipe(
      ofType(StockMovementActions.loadMovements, StockMovementActions.loadMoreMovements),
      withLatestFrom(store.select(selectList)),
      filter(
        ([action, list]) =>
          !!list.params && (action.type === StockMovementActions.loadMovements.type || list.isLoadingMore),
      ),
      switchMap(([action, list]) => {
        const append = action.type === StockMovementActions.loadMoreMovements.type;
        const page = append ? { cursor: list.nextCursor ?? undefined } : undefined;
        return service.getPage(list.params!, page).pipe(
          map(result => StockMovementActions.loadMovementsSuccess({ page: result, append })),
          catchError(error => of(StockMovementActions.loadMovementsFailure({ error: toError(error), append }))),
        );
      }),
    ),
  { functional: true },
);

/** `switchMap`: opening another product drops the previous request. */
export const loadCostHistory = createEffect(
  (actions$ = inject(Actions), service = inject(StockMovementService)) =>
    actions$.pipe(
      ofType(StockMovementActions.loadCostHistory),
      switchMap(({ productId }) =>
        service.getCostHistory(productId).pipe(
          map(history => StockMovementActions.loadCostHistorySuccess({ history })),
          catchError(error => of(StockMovementActions.loadCostHistoryFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

export const adjustStock = createEffect(
  (actions$ = inject(Actions), service = inject(StockMovementService)) =>
    actions$.pipe(
      ofType(StockMovementActions.adjustStock),
      concatMap(({ productId, adjustment: { variantId, countedQuantity, reason } }) =>
        service.adjust(productId, variantId, { countedQuantity, reason }).pipe(
          map(variant => StockMovementActions.adjustStockSuccess({ productId, variant })),
          catchError(error => of(StockMovementActions.adjustStockFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

/** The adjustment is the newest movement: the history is reloaded from its first page. */
export const reloadAfterAdjust = createEffect(
  (actions$ = inject(Actions)) =>
    actions$.pipe(
      ofType(StockMovementActions.adjustStockSuccess),
      map(({ productId }) => StockMovementActions.loadMovements({ productId })),
    ),
  { functional: true },
);
