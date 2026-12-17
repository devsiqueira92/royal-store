import { inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { Store } from '@ngrx/store';
import {
  catchError,
  concat,
  concatMap,
  filter,
  forkJoin,
  from,
  map,
  of,
  switchMap,
  withLatestFrom,
} from 'rxjs';
import { selectList, selectSelectedLabelProducts } from './product.selectors';
import { ProductService } from '../services/product.service';
import { ProductActions } from './product.actions';

/**
 * First page and next pages of the products list (067). One stream with switchMap: a restart (new
 * filters) cancels a next page still in flight, so no page of the old filters is ever appended.
 * The reducer has already run, so the slice read here holds the new filters / the pending cursor.
 */
export const loadProducts = createEffect(
  (
    actions$ = inject(Actions),
    store = inject(Store),
    productService = inject(ProductService),
  ) => {
    return actions$.pipe(
      ofType(ProductActions.loadProducts, ProductActions.loadMoreProducts),
      withLatestFrom(store.select(selectList)),
      // A next page needs a pending cursor; the reducer leaves isLoadingMore false otherwise.
      filter(
        ([action, list]) =>
          action.type === ProductActions.loadProducts.type || list.isLoadingMore,
      ),
      switchMap(([action, list]) => {
        const append = action.type === ProductActions.loadMoreProducts.type;
        const page = append ? { cursor: list.nextCursor ?? undefined } : undefined;
        return productService.getAll(list.params, page).pipe(
          map(result => ProductActions.loadProductsSuccess({ page: result, append })),
          catchError((error: HttpErrorResponse) =>
            of(
              ProductActions.loadProductsFailure({
                error: error.error?.message ?? 'error.unknowError',
                append,
              }),
            ),
          ),
        );
      }),
    );
  },
  {
    functional: true,
  },
);

/** The API takes at most this many ids per `by-ids` call. */
const BY_IDS_CHUNK = 100;

/** Full products for the rows ticked in the table, in the order they were ticked. */
export const loadLabelProducts = createEffect(
  (
    actions$ = inject(Actions),
    store = inject(Store),
    productService = inject(ProductService),
  ) => {
    return actions$.pipe(
      ofType(ProductActions.loadLabelProducts),
      withLatestFrom(store.select(selectSelectedLabelProducts)),
      switchMap(([, selected]) => {
        const ids = selected.map(product => product.id);
        if (ids.length === 0) {
          return of(ProductActions.loadLabelProductsSuccess({ products: [] }));
        }

        const chunks: string[][] = [];
        for (let i = 0; i < ids.length; i += BY_IDS_CHUNK) {
          chunks.push(ids.slice(i, i + BY_IDS_CHUNK));
        }

        return forkJoin(chunks.map(chunk => productService.getByIds(chunk))).pipe(
          map(pages => {
            const byId = new Map(pages.flat().map(product => [product.id, product]));
            const products = ids.flatMap(id => byId.get(id) ?? []);
            return ProductActions.loadLabelProductsSuccess({ products });
          }),
          catchError((error: HttpErrorResponse) =>
            of(
              ProductActions.loadLabelProductsFailure({
                error: error.error?.message ?? 'error.unknowError',
              }),
            ),
          ),
        );
      }),
    );
  },
  {
    functional: true,
  },
);

export const loadProductsSummary = createEffect(
  (actions$ = inject(Actions), productService = inject(ProductService)) => {
    return actions$.pipe(
      ofType(ProductActions.loadProductsSummary),
      switchMap(({ params }) =>
        productService.getSummary(params).pipe(
          map(summary => ProductActions.loadProductsSummarySuccess({ summary })),
          catchError((error: HttpErrorResponse) =>
            of(
              ProductActions.loadProductsSummaryFailure({
                error: error.error?.message ?? 'error.unknowError',
              }),
            ),
          ),
        ),
      ),
    );
  },
  {
    functional: true,
  },
);

export const loadProduct = createEffect(
  (actions$ = inject(Actions), productService = inject(ProductService)) => {
    return actions$.pipe(
      ofType(ProductActions.loadProduct),
      switchMap(({ id }) =>
        productService.getById(id).pipe(
          map(product => ProductActions.loadProductSuccess({ product })),
          catchError((error: HttpErrorResponse) =>
            of(
              ProductActions.loadProductFailure({
                error: error.error?.message ?? 'error.unknowError',
              }),
            ),
          ),
        ),
      ),
    );
  },
  {
    functional: true,
  },
);

export const createProduct = createEffect(
  (actions$ = inject(Actions), productService = inject(ProductService)) => {
    return actions$.pipe(
      ofType(ProductActions.createProduct),
      switchMap(({ request }) =>
        productService.create(request).pipe(
          map(product => ProductActions.createProductSuccess({ product })),
          catchError((error: HttpErrorResponse) =>
            of(
              ProductActions.createProductFailure({
                error: error.error?.message ?? 'error.unknowError',
              }),
            ),
          ),
        ),
      ),
    );
  },
  {
    functional: true,
  },
);

export const saveProductEdit = createEffect(
  (actions$ = inject(Actions), productService = inject(ProductService)) => {
    return actions$.pipe(
      ofType(ProductActions.saveProductEdit),
      switchMap(({ id: productId, request }) => {
        return productService.update(productId, request).pipe(
          map(product => ProductActions.updateProductSuccess({ product })),
          catchError((error: HttpErrorResponse) =>
            of(
              ProductActions.updateProductFailure({
                error: error.error?.message ?? 'error.unknowError',
              }),
            ),
          ),
        );
      }),
    );
  },
  {
    functional: true,
  },
);

export const removeProductVariant = createEffect(
  (actions$ = inject(Actions), productService = inject(ProductService)) => {
    return actions$.pipe(
      ofType(ProductActions.removeProductVariant),
      concatMap(({ variantId }) =>
        productService.removeVariant(variantId).pipe(
          map(() => ProductActions.removeProductVariantSuccess({ variantId })),
          catchError((error: HttpErrorResponse) =>
            of(
              ProductActions.removeProductVariantFailure({
                error: error.error?.message ?? 'error.unknowError',
              }),
            ),
          ),
        ),
      ),
    );
  },
  {
    functional: true,
  },
);

export const enableProduct = createEffect(
  (actions$ = inject(Actions), productService = inject(ProductService)) => {
    return actions$.pipe(
      ofType(ProductActions.enableProduct),
      concatMap(({ id }) =>
        productService.enable(id).pipe(
          map(() => ProductActions.enableProductSuccess({ id })),
          catchError((error: HttpErrorResponse) =>
            of(
              ProductActions.enableProductFailure({
                id,
                error: error.error?.message ?? 'error.unknowError',
              }),
            ),
          ),
        ),
      ),
    );
  },
  {
    functional: true,
  },
);

export const deleteProduct = createEffect(
  (actions$ = inject(Actions), productService = inject(ProductService)) => {
    return actions$.pipe(
      ofType(ProductActions.deleteProduct),
      concatMap(({ id }) =>
        productService.delete(id).pipe(
          map(() => ProductActions.deleteProductSuccess({ id })),
          catchError((error: HttpErrorResponse) =>
            of(
              ProductActions.deleteProductFailure({
                id,
                error: error.error?.message ?? 'error.unknowError',
              }),
            ),
          ),
        ),
      ),
    );
  },
  {
    functional: true,
  },
);

export const disableProduct = createEffect(
  (actions$ = inject(Actions), productService = inject(ProductService)) => {
    return actions$.pipe(
      ofType(ProductActions.disableProduct),
      concatMap(({ id }) =>
        productService.disable(id).pipe(
          map(() => ProductActions.disableProductSuccess({ id })),
          catchError((error: HttpErrorResponse) =>
            of(
              ProductActions.disableProductFailure({
                id,
                error: error.error?.message ?? 'error.unknowError',
              }),
            ),
          ),
        ),
      ),
    );
  },
  {
    functional: true,
  },
);
