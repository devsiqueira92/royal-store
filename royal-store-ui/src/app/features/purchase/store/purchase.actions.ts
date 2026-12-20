import { createActionGroup, emptyProps, props } from '@ngrx/store';
import { CursorPage } from '@app/shared/interfaces/cursor-page.interface';
import { CreateProductRequest } from '@app/features/product/interfaces/create-product-request.interface';
import {
  PurchasableVariant,
  Purchase,
  PurchaseListItem,
  PurchaseRequest,
  PurchasesFilter,
  UpdatePurchaseRequest,
} from '../interfaces/purchase.interface';

export const PurchaseActions = createActionGroup({
  source: 'Purchase',
  events: {
    /** A product registered from the purchase screen; its only variant is added to the purchase. */
    'Quick Create Product': props<{ request: CreateProductRequest }>(),
    'Quick Create Product Success': props<{ variant: PurchasableVariant }>(),
    'Quick Create Product Failure': props<{ error: string }>(),

    /** First page with new filters; next pages reuse them. */
    'Load Purchases': props<{ filter: PurchasesFilter }>(),
    'Load More Purchases': emptyProps(),
    'Load Purchases Success': props<{ page: CursorPage<PurchaseListItem>; append: boolean }>(),
    'Load Purchases Failure': props<{ error: string; append: boolean }>(),

    'Load Purchase': props<{ id: string }>(),
    'Load Purchase Success': props<{ purchase: Purchase }>(),
    'Load Purchase Failure': props<{ error: string }>(),
    'Clear Selected Purchase': emptyProps(),

    /** `receive`: receive it right after the draft is saved ("save and receive"). */
    'Create Purchase': props<{ request: PurchaseRequest; receive: boolean }>(),
    'Create Purchase Success': props<{ purchase: Purchase; receive: boolean }>(),
    'Create Purchase Failure': props<{ error: string }>(),

    'Update Purchase': props<{ request: UpdatePurchaseRequest; receive: boolean }>(),
    'Update Purchase Success': props<{ purchase: Purchase; receive: boolean }>(),
    'Update Purchase Failure': props<{ error: string }>(),

    'Receive Purchase': props<{ id: string; version: number }>(),
    'Receive Purchase Success': props<{ purchase: Purchase }>(),
    'Receive Purchase Failure': props<{ error: string }>(),

    'Cancel Purchase': props<{ id: string; version: number }>(),
    'Cancel Purchase Success': props<{ purchase: Purchase }>(),
    'Cancel Purchase Failure': props<{ error: string }>(),

    'Delete Purchase': props<{ id: string }>(),
    'Delete Purchase Success': props<{ id: string }>(),
    'Delete Purchase Failure': props<{ error: string }>(),

    'Search Variants': props<{ search: string }>(),
    'Search Variants Success': props<{ variants: PurchasableVariant[] }>(),
    'Search Variants Failure': props<{ error: string }>(),
  },
});
