import { CurrencyPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { filter, startWith } from 'rxjs';
import { CashMovementDirection } from '../../interfaces/cash-movement-request.interface';
import { CashShiftFacade } from '../../facade/cash-shift.facade';
import { RecordCashMovementRequest } from '../../interfaces/record-cash-movement-request.interface';

interface MovementOption {
  label: string;
  value: CashMovementDirection;
  icon: string;
}

const MOVEMENT_OPTIONS: MovementOption[] = [
  { label: 'cashShift.movement.addMoney', value: 'in', icon: 'pi-plus' },
  { label: 'cashShift.movement.removeMoney', value: 'out', icon: 'pi-minus' },
];

const QUICK_REASON_KEYS: Record<CashMovementDirection, string[]> = {
  in: [
    'cashShift.movement.quickReason.changeFund',
    'cashShift.movement.quickReason.ownerContribution',
    'cashShift.movement.quickReason.reimbursement',
  ],
  out: [
    'cashShift.movement.quickReason.bankDeposit',
    'cashShift.movement.quickReason.safeTransfer',
    'cashShift.movement.quickReason.refund',
  ],
};

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-cash-movement-form',
  imports: [
    ReactiveFormsModule,
    TranslatePipe,
    CurrencyPipe,
    ButtonModule,
    InputNumberModule,
    InputTextModule,
  ],
  templateUrl: './cash-movement-form.component.html',
  styleUrl: './cash-movement-form.component.scss',
})
export class CashMovementFormComponent {
  private readonly translateService = inject(TranslateService);
  private readonly cashShiftFacade = inject(CashShiftFacade);

  protected readonly movementOptions = MOVEMENT_OPTIONS;
  protected readonly movementType = signal<CashMovementDirection>('in');
  protected readonly quickReasons = computed(
    () => QUICK_REASON_KEYS[this.movementType()],
  );

  protected readonly isRecording = toSignal(
    this.cashShiftFacade.isRecordingMovement$,
    { initialValue: false },
  );
  private readonly current = toSignal(this.cashShiftFacade.current$, {
    initialValue: null,
  });

  /** Cash a withdrawal may take: the API rejects anything above the expected drawer. */
  protected readonly availableCash = computed(() =>
    Math.max(this.current()?.expectedCash ?? 0, 0),
  );

  protected readonly formGroup = new FormGroup({
    amount: new FormControl<number | null>(null, [
      Validators.required,
      Validators.min(0.01),
      (control: AbstractControl<number | null>) => this.withinDrawer(control),
    ]),
    reason: new FormControl<string | null>(null, [
      Validators.required,
      Validators.maxLength(200),
    ]),
  });

  private readonly reason = toSignal(
    this.formGroup.controls.reason.valueChanges.pipe(
      startWith(this.formGroup.controls.reason.value),
    ),
    { initialValue: null },
  );
  protected readonly reasonText = computed(() => this.reason()?.trim() ?? '');

  constructor() {
    // Clear the form only once the API accepted the movement, so a failed request keeps what was typed.
    // The success toast comes from the store effect, once, however many forms are on screen.
    this.cashShiftFacade.lastRecordedMovement$
      .pipe(
        filter(movement => movement !== null),
        takeUntilDestroyed(),
      )
      .subscribe(() => this.formGroup.reset());

    // The drawer limit moves with every sale and movement.
    effect(() => {
      this.availableCash();
      untracked(() => this.formGroup.controls.amount.updateValueAndValidity());
    });
  }

  protected selectType(type: CashMovementDirection): void {
    this.movementType.set(type);
    // The drawer limit applies to withdrawals only.
    this.formGroup.controls.amount.updateValueAndValidity();
  }

  protected isInvalid(controlName: 'amount' | 'reason'): boolean {
    const control = this.formGroup.controls[controlName];
    return control.touched && control.invalid;
  }

  protected hasError(controlName: 'amount' | 'reason', error: string): boolean {
    const control = this.formGroup.controls[controlName];
    return control.touched && control.hasError(error);
  }

  protected applyQuickReason(reasonKey: string): void {
    const control = this.formGroup.controls.reason;
    control.setValue(this.translateService.instant(reasonKey));
    control.markAsTouched();
  }

  protected isQuickReasonActive(reasonKey: string): boolean {
    return this.reasonText() === this.translateService.instant(reasonKey);
  }

  protected submit(): void {
    if (this.formGroup.invalid || this.isRecording()) {
      this.formGroup.markAllAsTouched();
      return;
    }
    const movement: RecordCashMovementRequest = {
      amount: this.formGroup.controls.amount.value!,
      description: this.formGroup.controls.reason.value!.trim(),
    };

    if (this.movementType() === 'in') {
      this.cashShiftFacade.recordSupplement(movement);
    } else {
      this.cashShiftFacade.recordWithdrawal(movement);
    }
  }

  private withinDrawer(control: AbstractControl<number | null>): ValidationErrors | null {
    if (this.movementType() !== 'out' || control.value === null) {
      return null;
    }
    return control.value > this.availableCash() ? { exceedsDrawer: true } : null;
  }
}
