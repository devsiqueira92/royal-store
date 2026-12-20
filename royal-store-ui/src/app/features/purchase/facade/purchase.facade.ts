import { inject, Injectable } from '@angular/core';
import { Actions, ofType } from '@ngrx/effects';
import { Store } from '@ngrx/store';
import { filter, map, Observable } from 'rxjs';
import { CreateProductRequest } from '@app/features/product/interfaces/create-product-request.interface';
import {
  PurchasableVariant,
  Purchase,
  PurchaseRequest,
  PurchasesFilter,
  UpdatePurchaseRequest,
} from '../interfaces/purchase.interface';
import { PurchaseActions } from '../store/purchase.actions';
import {
  selectIsCreatingProduct,
  selectIsLoadingMorePurchases,
  selectIsLoadingPurchases,
  selectIsLoadingSelected,
  selectIsSaving,
  selectIsSearchingVariants,
  selectPurchases,
  selectPurchasesHasMore,
  selectPurchasesLoadMoreFailed,
  selectSelected,
  selectVariantResults,
} from '../store/purchase.selectors';

@Injectable({
  providedIn: 'root',
})
export class PurchaseFacade {
  private readonly store = inject(Store);
  private readonly actions$ = inject(Actions);

  readonly purchases$ = this.store.select(selectPurchases);
  readonly isLoadingPurchases$ = this.store.select(selectIsLoadingPurchases);
  readonly isLoadingMorePurchases$ = this.store.select(selectIsLoadingMorePurchases);
  readonly purchasesHasMore$ = this.store.select(selectPurchasesHasMore);
  readonly purchasesLoadMoreFailed$ = this.store.select(selectPurchasesLoadMoreFailed);

  readonly selected$ = this.store.select(selectSelected);
  readonly isLoadingSelected$ = this.store.select(selectIsLoadingSelected);
  readonly isSaving$ = this.store.select(selectIsSaving);
  readonly variantResults$ = this.store.select(selectVariantResults);
  readonly isSearchingVariants$ = this.store.select(selectIsSearchingVariants);
  readonly isCreatingProduct$ = this.store.select(selectIsCreatingProduct);

  /** Emits the new product's variant once the catalog accepted a quick registration. */
  readonly productCreated$: Observable<PurchasableVariant> = this.actions$.pipe(
    ofType(PurchaseActions.quickCreateProductSuccess),
    map(({ variant }) => variant),
  );

  /**
   * Emits a purchase once the API accepted a plain save (not "save and receive", which ends at
   * {@link received$}).
   */
  readonly saved$: Observable<Purchase> = this.actions$.pipe(
    ofType(PurchaseActions.createPurchaseSuccess, PurchaseActions.updatePurchaseSuccess),
    filter(({ receive }) => !receive),
    map(({ purchase }) => purchase),
  );

  readonly received$: Observable<Purchase> = this.actions$.pipe(
    ofType(PurchaseActions.receivePurchaseSuccess),
    map(({ purchase }) => purchase),
  );

  readonly cancelled$: Observable<Purchase> = this.actions$.pipe(
    ofType(PurchaseActions.cancelPurchaseSuccess),
    map(({ purchase }) => purchase),
  );

  readonly deleted$: Observable<string> = this.actions$.pipe(
    ofType(PurchaseActions.deletePurchaseSuccess),
    map(({ id }) => id),
  );

  loadPurchases(filter: PurchasesFilter): void {
    this.store.dispatch(PurchaseActions.loadPurchases({ filter }));
  }

  loadMorePurchases(): void {
    this.store.dispatch(PurchaseActions.loadMorePurchases());
  }

  loadPurchase(id: string): void {
    this.store.dispatch(PurchaseActions.loadPurchase({ id }));
  }

  clearSelected(): void {
    this.store.dispatch(PurchaseActions.clearSelectedPurchase());
  }

  create(request: PurchaseRequest, receive: boolean): void {
    this.store.dispatch(PurchaseActions.createPurchase({ request, receive }));
  }

  update(request: UpdatePurchaseRequest, receive: boolean): void {
    this.store.dispatch(PurchaseActions.updatePurchase({ request, receive }));
  }

  receive(id: string, version: number): void {
    this.store.dispatch(PurchaseActions.receivePurchase({ id, version }));
  }

  cancel(id: string, version: number): void {
    this.store.dispatch(PurchaseActions.cancelPurchase({ id, version }));
  }

  delete(id: string): void {
    this.store.dispatch(PurchaseActions.deletePurchase({ id }));
  }

  quickCreateProduct(request: CreateProductRequest): void {
    this.store.dispatch(PurchaseActions.quickCreateProduct({ request }));
  }

  searchVariants(search: string): void {
    this.store.dispatch(PurchaseActions.searchVariants({ search }));
  }
}
