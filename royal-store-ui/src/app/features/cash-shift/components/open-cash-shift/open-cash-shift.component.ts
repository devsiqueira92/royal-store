import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  output,
} from '@angular/core';
import { Router } from '@angular/router';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import {
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { DynamicDialogRef } from 'primeng/dynamicdialog';
import { filter, take } from 'rxjs';
import { InputNumberFieldComponent } from '@app/shared/components/form-fields/input-number-field/input-number-field.component';
import { CashShiftFacade } from '../../facade/cash-shift.facade';
import { CashShift } from '../../interfaces/cash-shift.interface';
import { PendingValidationShift } from '../../interfaces/pending-validation-shift.interface';
import { cashShiftManagementLink } from '../../utils/cash-shift-link.util';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-open-cash-shift',
  imports: [
    DatePipe,
    ReactiveFormsModule,
    TranslatePipe,
    ButtonModule,
    InputNumberFieldComponent,
  ],
  templateUrl: './open-cash-shift.component.html',
  styleUrl: './open-cash-shift.component.scss',
})
export class OpenCashShiftComponent {
  private readonly ref = inject(DynamicDialogRef);
  private readonly cashShiftFacade = inject(CashShiftFacade);
  private readonly router = inject(Router);

  readonly opened = output<CashShift>();

  protected readonly submitting = toSignal(this.cashShiftFacade.isOpening$, {
    initialValue: false,
  });

  private readonly pendingValidation = toSignal(this.cashShiftFacade.pendingValidation$, {
    initialValue: [] as PendingValidationShift[],
  });
  /** Opening waits for the answer: a shift waiting for validation blocks it. */
  protected readonly pendingValidationLoaded = toSignal(this.cashShiftFacade.pendingValidationLoaded$, {
    initialValue: false,
  });
  /** The oldest shift the system closed that the user still has to count and confirm. */
  protected readonly blockingShift = computed(() => this.pendingValidation()[0] ?? null);

  protected readonly formGroup = new FormGroup({
    openingBalance: new FormControl<number | null>(null, [
      Validators.required,
      Validators.min(0.01),
    ]),
  });

  constructor() {
    this.cashShiftFacade.loadPendingValidation();

    this.cashShiftFacade.current$
      .pipe(
        filter(cashShift => !!cashShift),
        take(1),
        takeUntilDestroyed(),
      )
      .subscribe(cashShift => {
        this.ref.close(cashShift);
        this.opened.emit(cashShift!);
      });
  }

  protected validate(shift: PendingValidationShift): void {
    const { commands, queryParams } = cashShiftManagementLink(shift.id);
    this.ref.close();
    this.router.navigate(commands, { queryParams });
  }

  protected confirm(): void {
    if (this.formGroup.invalid || this.submitting() || this.blockingShift()) {
      this.formGroup.markAllAsTouched();
      return;
    }
    this.cashShiftFacade.openCashShift({
      openingBalance: this.formGroup.controls.openingBalance.value!,
    });
  }
}
