import { inject } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { TranslateService } from '@ngx-translate/core';
import { Store } from '@ngrx/store';
import { catchError, concatMap, exhaustMap, filter, map, of, switchMap, tap, withLatestFrom } from 'rxjs';
import { NotificationService } from '@app/shared/services/notification.service';
import { CashShiftService } from '../services/cash-shift.service';
import { PENDING_VALIDATION_ERROR_CODE } from '../interfaces/pending-validation-shift.interface';
import { CashShiftActions } from './cash-shift.actions';
import {
  selectIsLoadingMoreMovements,
  selectMovementsNextCursor,
  selectMovementsShiftId,
} from './cash-shift.selectors';

export const loadCashShifts = createEffect(
  (actions$ = inject(Actions), cashShiftService = inject(CashShiftService)) => {
    return actions$.pipe(
      ofType(CashShiftActions.loadShifts),
      switchMap(() =>
        cashShiftService.getAll().pipe(
          map(shifts => CashShiftActions.loadShiftsSuccess({ shifts })),
          catchError((error: HttpErrorResponse) =>
            of(
              CashShiftActions.loadShiftsFailure({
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

export const loadCashShiftDetails = createEffect(
  (actions$ = inject(Actions), cashShiftService = inject(CashShiftService)) => {
    return actions$.pipe(
      ofType(CashShiftActions.loadShiftDetails),
      switchMap(({ shiftId }) =>
        cashShiftService.getById(shiftId).pipe(
          map(shiftDetails => CashShiftActions.loadShiftDetailsSuccess({ shiftDetails })),
          catchError((error: HttpErrorResponse) =>
            of(
              CashShiftActions.loadShiftDetailsFailure({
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

// refreshCurrent keeps currentLoaded untouched so the layout does not tear down the page.
export const loadCurrentCashShift = createEffect(
  (actions$ = inject(Actions), cashShiftService = inject(CashShiftService)) => {
    return actions$.pipe(
      ofType(CashShiftActions.loadCurrent, CashShiftActions.refreshCurrent),
      switchMap(() =>
        cashShiftService.getCurrent().pipe(
          map(cashShift => CashShiftActions.loadCurrentSuccess({ cashShift })),
          catchError((error: HttpErrorResponse) =>
            of(
              CashShiftActions.loadCurrentFailure({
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

export const openCashShift = createEffect(
  (actions$ = inject(Actions), cashShiftService = inject(CashShiftService)) => {
    return actions$.pipe(
      ofType(CashShiftActions.openCashShift),
      switchMap(({ request }) =>
        cashShiftService.open(request).pipe(
          map(cashShift => CashShiftActions.openCashShiftSuccess({ cashShift })),
          catchError((error: HttpErrorResponse) => {
            const failure = CashShiftActions.openCashShiftFailure({
              error: error.error?.message ?? 'error.unknowError',
            });
            // A shift the system closed since the screen loaded: show it, so it can be validated.
            return error.error?.code === PENDING_VALIDATION_ERROR_CODE
              ? of(failure, CashShiftActions.loadPendingValidation())
              : of(failure);
          }),
        ),
      ),
    );
  },
  {
    functional: true,
  },
);

export const loadPendingValidation = createEffect(
  (actions$ = inject(Actions), cashShiftService = inject(CashShiftService)) => {
    return actions$.pipe(
      ofType(CashShiftActions.loadPendingValidation),
      switchMap(() =>
        cashShiftService.getPendingValidation().pipe(
          map(shifts => CashShiftActions.loadPendingValidationSuccess({ shifts })),
          catchError((error: HttpErrorResponse) =>
            of(
              CashShiftActions.loadPendingValidationFailure({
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

export const closeCashShift = createEffect(
  (actions$ = inject(Actions), cashShiftService = inject(CashShiftService)) => {
    return actions$.pipe(
      ofType(CashShiftActions.closeCashShift),
      switchMap(({ request, shiftId }) =>
        cashShiftService.close(request, shiftId).pipe(
          map(result => CashShiftActions.closeCashShiftSuccess({ result })),
          catchError((error: HttpErrorResponse) =>
            of(
              CashShiftActions.closeCashShiftFailure({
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

export const confirmCashShift = createEffect(
  (actions$ = inject(Actions), cashShiftService = inject(CashShiftService)) => {
    return actions$.pipe(
      ofType(CashShiftActions.confirmCashShift),
      exhaustMap(({ request, shiftId }) =>
        cashShiftService.confirm(request, shiftId).pipe(
          map(result => CashShiftActions.closeCashShiftSuccess({ result })),
          catchError((error: HttpErrorResponse) =>
            of(
              CashShiftActions.closeCashShiftFailure({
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

/** First page and next pages in one stream, as in the notifications inbox: loading the shift again drops a
 * next page still in flight. A next page goes only when the reducer accepted it (isLoadingMoreMovements). */
export const loadCashShiftMovements = createEffect(
  (
    actions$ = inject(Actions),
    store = inject(Store),
    cashShiftService = inject(CashShiftService),
  ) => {
    return actions$.pipe(
      ofType(CashShiftActions.loadMovements, CashShiftActions.loadMoreMovements),
      withLatestFrom(
        store.select(selectMovementsShiftId),
        store.select(selectMovementsNextCursor),
        store.select(selectIsLoadingMoreMovements),
      ),
      filter(
        ([action, shiftId, , isLoadingMore]) =>
          action.type === CashShiftActions.loadMovements.type || (isLoadingMore && shiftId !== null),
      ),
      switchMap(([action, loadedShiftId, nextCursor]) => {
        const append = action.type === CashShiftActions.loadMoreMovements.type;
        const shiftId = 'shiftId' in action ? action.shiftId : loadedShiftId!;
        return cashShiftService
          .getMovements(shiftId, append ? { cursor: nextCursor ?? undefined } : undefined)
          .pipe(
            map(page => CashShiftActions.loadMovementsSuccess({ shiftId, page, append })),
            catchError((error: HttpErrorResponse) =>
              of(
                CashShiftActions.loadMovementsFailure({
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

// The optimistic totals in the reducer cover the instant feedback; the server copy settles anything
// the client cannot know (a sale registered meanwhile, rounding).
export const refreshCurrentAfterMovement = createEffect(
  (actions$ = inject(Actions)) => {
    return actions$.pipe(
      ofType(CashShiftActions.recordCashMovementSuccess),
      map(() => CashShiftActions.refreshCurrent()),
    );
  },
  {
    functional: true,
  },
);

export const notifyCashMovementRecorded = createEffect(
  (
    actions$ = inject(Actions),
    notificationService = inject(NotificationService),
    translateService = inject(TranslateService),
  ) => {
    return actions$.pipe(
      ofType(CashShiftActions.recordCashMovementSuccess),
      tap(({ movement }) => {
        const isSupplement = movement.type === 'supplement';
        notificationService.success({
          summary: translateService.instant(
            isSupplement
              ? 'cashShift.movement.addedSummary'
              : 'cashShift.movement.removedSummary',
          ),
          detail: translateService.instant(
            isSupplement
              ? 'cashShift.movement.addedSuccess'
              : 'cashShift.movement.removedSuccess',
            {
              amount: movement.amount.toLocaleString('pt-BR', {
                minimumFractionDigits: 2,
                maximumFractionDigits: 2,
              }),
            },
          ),
        });
      }),
    );
  },
  {
    functional: true,
    dispatch: false,
  },
);

// concatMap: writes must not be cancelled by a later dispatch.
export const recordSupplement = createEffect(
  (actions$ = inject(Actions), cashShiftService = inject(CashShiftService)) => {
    return actions$.pipe(
      ofType(CashShiftActions.recordSupplement),
      concatMap(({ request }) =>
        cashShiftService.recordSupplement(request).pipe(
          map(movement => CashShiftActions.recordCashMovementSuccess({ movement })),
          catchError((error: HttpErrorResponse) =>
            of(
              CashShiftActions.recordCashMovementFailure({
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

export const recordWithdrawal = createEffect(
  (actions$ = inject(Actions), cashShiftService = inject(CashShiftService)) => {
    return actions$.pipe(
      ofType(CashShiftActions.recordWithdrawal),
      concatMap(({ request }) =>
        cashShiftService.recordWithdrawal(request).pipe(
          map(movement => CashShiftActions.recordCashMovementSuccess({ movement })),
          catchError((error: HttpErrorResponse) =>
            of(
              CashShiftActions.recordCashMovementFailure({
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
