import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, inject } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { ExpenseFacade } from '@app/features/expense/facade/expense.facade';
import { FinancialAccount } from '@app/features/expense/interfaces/expense.interface';
import { ButtonComponent } from '@app/shared/components/button/button.component';
import { DatepickerFieldComponent } from '@app/shared/components/form-fields/datepicker-field/datepicker-field.component';
import { InputFieldComponent } from '@app/shared/components/form-fields/input-field/input-field.component';
import { InputNumberFieldComponent } from '@app/shared/components/form-fields/input-number-field/input-number-field.component';
import { SelectFieldComponent } from '@app/shared/components/form-fields/select-field/select-field.component';
import { Options } from '@app/shared/interceptors/options.interface';
import { PlainDatePipe } from '@app/shared/pipes/plain-date.pipe';
import { DetailsSidebarService } from '@app/shared/services/details-sidebar.service';
import { formatDateOnly } from '@app/shared/utils/date-only.util';
import { ReceivableFacade } from '../../facade/receivable.facade';
import { Receivable } from '../../interfaces/receivable.interface';

const NOTES_MAX_LENGTH = 250;

/** What usually comes in: a customer pays the installment and its late charges; an acquirer deposits it net. */
const expectedAmount = (receivable: Receivable): number =>
  receivable.status === 'scheduled' ? receivable.netAmount : receivable.amount + receivable.lateCharge;

/**
 * The baixa of an installment, in the details drawer. The amount starts at what usually comes in and stays
 * editable: the store may waive the late charges, or the acquirer deposit a different figure. The drawer
 * closes only once the API accepted it.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-receivable-receive-form',
  imports: [
    ReactiveFormsModule,
    TranslatePipe,
    CurrencyPipe,
    PlainDatePipe,
    ButtonComponent,
    DatepickerFieldComponent,
    InputFieldComponent,
    InputNumberFieldComponent,
    SelectFieldComponent,
  ],
  templateUrl: './receivable-receive-form.component.html',
  styleUrl: './receivable-receive-form.component.scss',
})
export class ReceivableReceiveFormComponent {
  private readonly receivableFacade = inject(ReceivableFacade);
  private readonly expenseFacade = inject(ExpenseFacade);
  private readonly sidebar = inject(DetailsSidebarService);

  protected readonly receivable = toSignal(this.receivableFacade.selected$, {
    initialValue: null as Receivable | null,
  });
  protected readonly isSaving = toSignal(this.receivableFacade.isSaving$, { initialValue: false });

  private readonly accounts = toSignal(this.expenseFacade.financialAccounts$, {
    initialValue: [] as FinancialAccount[],
  });
  protected readonly accountOptions = computed<Options[]>(() =>
    this.accounts()
      .filter(account => account.isActive)
      .map(account => ({ code: account.id, description: account.name })),
  );

  protected readonly today = new Date();

  protected readonly formGroup = new FormGroup({
    amount: new FormControl<number | null>(null, [Validators.required, Validators.min(0.01)]),
    receivedOn: new FormControl<Date | null>(new Date(), [Validators.required]),
    financialAccountId: new FormControl<string | null>(null, [Validators.required]),
    notes: new FormControl<string | null>(null, [Validators.maxLength(NOTES_MAX_LENGTH)]),
  });

  constructor() {
    this.expenseFacade.loadFinancialAccounts();
    this.receivableFacade.received$.pipe(takeUntilDestroyed()).subscribe(() => this.onClose());

    effect(() => {
      const receivable = this.receivable();
      const options = this.accountOptions();
      this.formGroup.reset({
        amount: receivable ? expectedAmount(receivable) : null,
        receivedOn: new Date(),
        // With a single account there is nothing to choose, so it is pre-picked.
        financialAccountId: options.length === 1 ? options[0].code : null,
        notes: null,
      });
    });
  }

  protected onClose(): void {
    this.receivableFacade.clearSelected();
    this.sidebar.closeDrawer();
  }

  protected onSubmit(): void {
    const receivable = this.receivable();
    if (!receivable || this.formGroup.invalid || this.isSaving()) {
      this.formGroup.markAllAsTouched();
      return;
    }

    const { amount, receivedOn, financialAccountId, notes } = this.formGroup.getRawValue();
    this.receivableFacade.receive(receivable.id, {
      amount: amount ?? 0,
      receivedOn: formatDateOnly(receivedOn)!,
      financialAccountId: financialAccountId!,
      notes: notes?.trim() || null,
    });
  }
}
