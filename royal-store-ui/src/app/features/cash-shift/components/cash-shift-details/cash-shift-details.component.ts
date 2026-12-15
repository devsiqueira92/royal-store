import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { filter, map, take } from 'rxjs';
import { CashShiftFacade } from '../../facade/cash-shift.facade';
import { CashShift } from '../../interfaces/cash-shift.interface';
import { CashShiftOverview } from '../../interfaces/cash-shift-overview.interface';
import { CashMovementResponse } from '../../interfaces/cash-movement-response.interface';
import { CloseCashShiftRequest } from '../../interfaces/close-cash-shift-request.interface';
import { CashShiftSummaryComponent } from '../cash-shift-summary/cash-shift-summary.component';
import { CashMovementFormComponent } from '../cash-movement-form/cash-movement-form.component';
import { CashMovementListComponent } from '../cash-movement-list/cash-movement-list.component';
import { CloseShiftFormComponent } from '../close-shift-form/close-shift-form.component';
import { DetailLayoutComponent } from '@app/shared/components/layouts/detail-layout/detail-layout.component';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    TranslatePipe,
    CashShiftSummaryComponent,
    CashMovementFormComponent,
    CashMovementListComponent,
    CloseShiftFormComponent,
    DetailLayoutComponent,
  ],
  templateUrl: './cash-shift-details.component.html',
  styleUrl: './cash-shift-details.component.scss',
})
export class CashShiftDetailsComponent {
  private readonly cashShiftFacade = inject(CashShiftFacade);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  // paramMap instead of snapshot: the component is reused when navigating between ids.
  // /cash-shift/:id is read-only; closing happens only on /cash-shift/management.
  private readonly viewShiftId = toSignal(
    this.route.paramMap.pipe(map(params => params.get('id'))),
    { initialValue: this.route.snapshot.paramMap.get('id') },
  );

  // management?shift=<id>: another operator's shift, closed by its operator or a cashRegister.close holder.
  private readonly managedShiftId = toSignal(
    this.route.queryParamMap.pipe(map(params => params.get('shift'))),
    { initialValue: this.route.snapshot.queryParamMap.get('shift') },
  );

  private readonly current = toSignal(this.cashShiftFacade.current$, {
    initialValue: null as CashShift | null,
  });
  private readonly details = toSignal(this.cashShiftFacade.shiftDetails$, {
    initialValue: null,
  });
  private readonly movements = toSignal(this.cashShiftFacade.movements$, {
    initialValue: [] as CashMovementResponse[],
  });
  private readonly movementsShiftId = toSignal(
    this.cashShiftFacade.movementsShiftId$,
    { initialValue: null },
  );
  protected readonly hasMoreMovements = toSignal(this.cashShiftFacade.hasMoreMovements$, {
    initialValue: false,
  });
  protected readonly isLoadingMoreMovements = toSignal(
    this.cashShiftFacade.isLoadingMoreMovements$,
    { initialValue: false },
  );
  protected readonly isClosing = toSignal(this.cashShiftFacade.isClosing$, {
    initialValue: false,
  });

  private readonly isManagement = computed(() => !this.viewShiftId());

  // The shift loaded by id: the viewed one, or another operator's shift under management.
  private readonly byIdShiftId = computed(() => {
    const viewShiftId = this.viewShiftId();
    if (viewShiftId) {
      return viewShiftId;
    }
    const managedShiftId = this.managedShiftId();
    return managedShiftId && managedShiftId !== this.current()?.id
      ? managedShiftId
      : null;
  });

  protected readonly cashShift = computed<CashShiftOverview | null>(() => {
    const byIdShiftId = this.byIdShiftId();
    if (!byIdShiftId) {
      return this.current();
    }

    const details = this.details();
    return details?.id === byIdShiftId ? details : null;
  });

  // Movement endpoints act on the caller's current shift only.
  protected readonly editableShift = computed(() =>
    this.byIdShiftId() ? null : this.current(),
  );
  protected readonly shiftData = computed<CashShiftOverview | CashShift>(
    () => this.cashShift()!,
  );

  private readonly shiftId = computed(() => this.cashShift()?.id ?? null);

  protected readonly shiftMovements = computed(() =>
    this.movementsShiftId() === this.shiftId() ? this.movements() : [],
  );

  protected readonly isOpen = computed(() => !this.cashShift()?.closedAt);

  // Closed by the system at the end of its day: counted and confirmed here, as a close.
  protected readonly isPendingValidation = computed(
    () => this.cashShift()?.status === 'pendingValidation',
  );

  // Only on the management page. By id the API says whether the caller operates the shift or
  // holds cashRegister.close; without an id it is the caller's own shift.
  protected readonly canClose = computed(() => {
    if (!this.isManagement()) {
      return false;
    }
    if (this.isPendingValidation()) {
      return this.details()?.canClose ?? false;
    }
    if (!this.isOpen()) {
      return false;
    }
    return this.byIdShiftId()
      ? (this.details()?.canClose ?? false)
      : this.current() !== null;
  });

  protected readonly shiftMeta = computed(
    () => this.cashShift()?.id.slice(-5) ?? '',
  );

  constructor() {
    effect(() => {
      const byIdShiftId = this.byIdShiftId();
      if (byIdShiftId) {
        this.cashShiftFacade.loadShiftDetails(byIdShiftId);
      } else {
        this.cashShiftFacade.refreshCurrent();
      }
    });

    effect(() => {
      const shiftId = this.shiftId();
      if (shiftId) {
        this.cashShiftFacade.loadMovements(shiftId);
      }
    });
  }

  protected loadMoreMovements(): void {
    this.cashShiftFacade.loadMoreMovements();
  }

  protected closeShift(request: CloseCashShiftRequest): void {
    if (this.isClosing() || !this.canClose()) {
      return;
    }

    const byIdShiftId = this.byIdShiftId();
    if (byIdShiftId) {
      // Once closed, the read-only page shows its closing balance and reason.
      this.cashShiftFacade.shiftDetails$
        .pipe(
          filter(details => details?.id === byIdShiftId && details.status === 'closed'),
          take(1),
          takeUntilDestroyed(this.destroyRef),
        )
        .subscribe(() =>
          this.router.navigate(['/cash-shift', byIdShiftId], {
            replaceUrl: true,
          }),
        );

      if (this.isPendingValidation()) {
        this.cashShiftFacade.confirmCashShift(request, byIdShiftId);
      } else {
        this.cashShiftFacade.closeCashShift(request, byIdShiftId);
      }
      return;
    }

    this.cashShiftFacade.current$
      .pipe(
        filter(cashShift => !cashShift),
        take(1),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => this.router.navigate(['/dashboard']));

    this.cashShiftFacade.closeCashShift(request);
  }
}
