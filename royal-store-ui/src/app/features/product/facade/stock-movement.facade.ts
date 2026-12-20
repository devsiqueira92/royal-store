import { inject, Injectable } from '@angular/core';
import { Actions, ofType } from '@ngrx/effects';
import { Store } from '@ngrx/store';
import { map, Observable } from 'rxjs';
import { StockAdjusted, StockAdjustment } from '../interfaces/stock-movement.interface';
import { StockMovementActions } from '../store/stock-movement.actions';
import {
  selectCostHistory,
  selectCostHistoryError,
  selectIsAdjusting,
  selectIsLoadingCostHistory,
  selectIsLoadingMoreMovements,
  selectIsLoadingMovements,
  selectMovements,
  selectMovementsHasMore,
  selectMovementsLoadMoreFailed,
  selectMovementsProductId,
} from '../store/stock-movement.selectors';

@Injectable({
  providedIn: 'root',
})
export class StockMovementFacade {
  private readonly store = inject(Store);
  private readonly actions$ = inject(Actions);

  readonly movements$ = this.store.select(selectMovements);
  readonly productId$ = this.store.select(selectMovementsProductId);
  readonly isLoading$ = this.store.select(selectIsLoadingMovements);
  readonly isLoadingMore$ = this.store.select(selectIsLoadingMoreMovements);
  readonly hasMore$ = this.store.select(selectMovementsHasMore);
  readonly loadMoreFailed$ = this.store.select(selectMovementsLoadMoreFailed);
  readonly isAdjusting$ = this.store.select(selectIsAdjusting);

  readonly costHistory$ = this.store.select(selectCostHistory);
  readonly isLoadingCostHistory$ = this.store.select(selectIsLoadingCostHistory);
  readonly costHistoryError$ = this.store.select(selectCostHistoryError);

  /** Emits once the API accepted an adjustment, with the variant as it now stands. */
  readonly adjusted$: Observable<StockAdjusted> = this.actions$.pipe(
    ofType(StockMovementActions.adjustStockSuccess),
    map(({ productId, variant }) => ({ productId, variant })),
  );

  load(productId: string): void {
    this.store.dispatch(StockMovementActions.loadMovements({ productId }));
  }

  loadCostHistory(productId: string): void {
    this.store.dispatch(StockMovementActions.loadCostHistory({ productId }));
  }

  loadMore(): void {
    this.store.dispatch(StockMovementActions.loadMoreMovements());
  }

  clear(): void {
    this.store.dispatch(StockMovementActions.clearMovements());
  }

  adjust(productId: string, adjustment: StockAdjustment): void {
    this.store.dispatch(StockMovementActions.adjustStock({ productId, adjustment }));
  }
}
