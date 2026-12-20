import { inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { Store } from '@ngrx/store';
import { catchError, concatMap, debounceTime, filter, map, of, switchMap, withLatestFrom } from 'rxjs';
import { ProductService } from '@app/features/product/services/product.service';
import { Product } from '@app/features/product/interfaces/product.interface';
import { PurchasableVariant } from '../interfaces/purchase.interface';
import { PurchaseService } from '../services/purchase.service';
import { PurchaseActions } from './purchase.actions';
import { selectList } from './purchase.selectors';

const toError = (error: HttpErrorResponse): string => error.error?.message ?? 'error.unknowError';

const VARIANT_SEARCH_DEBOUNCE_MS = 250;

/** First page and next pages of the list; a next page needs a pending cursor (the reducer checks). */
export const loadPurchases = createEffect(
  (actions$ = inject(Actions), store = inject(Store), service = inject(PurchaseService)) =>
    actions$.pipe(
      ofType(PurchaseActions.loadPurchases, PurchaseActions.loadMorePurchases),
      withLatestFrom(store.select(selectList)),
      filter(([action, list]) => action.type === PurchaseActions.loadPurchases.type || list.isLoadingMore),
      switchMap(([action, list]) => {
        const append = action.type === PurchaseActions.loadMorePurchases.type;
        const page = append ? { cursor: list.nextCursor ?? undefined } : undefined;
        return service.getPage(list.params, page).pipe(
          map(result => PurchaseActions.loadPurchasesSuccess({ page: result, append })),
          catchError(error => of(PurchaseActions.loadPurchasesFailure({ error: toError(error), append }))),
        );
      }),
    ),
  { functional: true },
);

export const loadPurchase = createEffect(
  (actions$ = inject(Actions), service = inject(PurchaseService)) =>
    actions$.pipe(
      ofType(PurchaseActions.loadPurchase),
      switchMap(({ id }) =>
        service.getById(id).pipe(
          map(purchase => PurchaseActions.loadPurchaseSuccess({ purchase })),
          catchError(error => of(PurchaseActions.loadPurchaseFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

export const createPurchase = createEffect(
  (actions$ = inject(Actions), service = inject(PurchaseService)) =>
    actions$.pipe(
      ofType(PurchaseActions.createPurchase),
      concatMap(({ request, receive }) =>
        service.create(request).pipe(
          map(purchase => PurchaseActions.createPurchaseSuccess({ purchase, receive })),
          catchError(error => of(PurchaseActions.createPurchaseFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

export const updatePurchase = createEffect(
  (actions$ = inject(Actions), service = inject(PurchaseService)) =>
    actions$.pipe(
      ofType(PurchaseActions.updatePurchase),
      concatMap(({ request, receive }) =>
        service.update(request).pipe(
          map(purchase => PurchaseActions.updatePurchaseSuccess({ purchase, receive })),
          catchError(error => of(PurchaseActions.updatePurchaseFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

/** "Save and receive": the draft is saved first, then received at the version the save returned. */
export const receiveAfterSave = createEffect(
  (actions$ = inject(Actions)) =>
    actions$.pipe(
      ofType(PurchaseActions.createPurchaseSuccess, PurchaseActions.updatePurchaseSuccess),
      filter(({ receive }) => receive),
      map(({ purchase }) => PurchaseActions.receivePurchase({ id: purchase.id, version: purchase.version })),
    ),
  { functional: true },
);

export const receivePurchase = createEffect(
  (actions$ = inject(Actions), service = inject(PurchaseService)) =>
    actions$.pipe(
      ofType(PurchaseActions.receivePurchase),
      concatMap(({ id, version }) =>
        service.receive(id, version).pipe(
          map(purchase => PurchaseActions.receivePurchaseSuccess({ purchase })),
          catchError(error => of(PurchaseActions.receivePurchaseFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

export const cancelPurchase = createEffect(
  (actions$ = inject(Actions), service = inject(PurchaseService)) =>
    actions$.pipe(
      ofType(PurchaseActions.cancelPurchase),
      concatMap(({ id, version }) =>
        service.cancel(id, version).pipe(
          map(purchase => PurchaseActions.cancelPurchaseSuccess({ purchase })),
          catchError(error => of(PurchaseActions.cancelPurchaseFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

export const deletePurchase = createEffect(
  (actions$ = inject(Actions), service = inject(PurchaseService)) =>
    actions$.pipe(
      ofType(PurchaseActions.deletePurchase),
      concatMap(({ id }) =>
        service.delete(id).pipe(
          map(() => PurchaseActions.deletePurchaseSuccess({ id })),
          catchError(error => of(PurchaseActions.deletePurchaseFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

/** Debounced here, so every caller types freely; a newer term cancels the older request. */
/** Size / color / option, else the product's name: the API's `ProductVariant.BuildLabel`. */
const toPurchasable = (product: Product): PurchasableVariant => {
  const variant = product.variants[0];
  return {
    productId: product.id,
    variantId: variant.id,
    productName: product.name,
    variantLabel:
      [variant.size, variant.color, variant.optionName].filter(part => !!part?.trim()).join(' / ') || product.name,
    sku: variant.sku ?? product.sku,
    barcode: variant.barcode ?? null,
    stockTrack: product.stockTrack,
    stockQuantity: variant.stockQuantity ?? null,
    currentCost: product.baseCostPrice ?? 0,
  };
};

/** Registers the product with the catalog's own endpoint; the purchase then takes its only variant. */
export const quickCreateProduct = createEffect(
  (actions$ = inject(Actions), productService = inject(ProductService)) =>
    actions$.pipe(
      ofType(PurchaseActions.quickCreateProduct),
      concatMap(({ request }) =>
        productService.create(request).pipe(
          map(product => PurchaseActions.quickCreateProductSuccess({ variant: toPurchasable(product) })),
          catchError(error => of(PurchaseActions.quickCreateProductFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);

export const searchVariants = createEffect(
  (actions$ = inject(Actions), service = inject(PurchaseService)) =>
    actions$.pipe(
      ofType(PurchaseActions.searchVariants),
      debounceTime(VARIANT_SEARCH_DEBOUNCE_MS),
      map(({ search }) => search.trim()),
      switchMap(search =>
        service.searchVariants(search).pipe(
          map(variants => PurchaseActions.searchVariantsSuccess({ variants })),
          catchError(error => of(PurchaseActions.searchVariantsFailure({ error: toError(error) }))),
        ),
      ),
    ),
  { functional: true },
);
