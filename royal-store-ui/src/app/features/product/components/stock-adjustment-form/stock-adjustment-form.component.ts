import { ChangeDetectionStrategy, Component, computed, effect, input, output, untracked } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { startWith } from 'rxjs';
import { STOCK_REASON_MAX_LENGTH, StockAdjustment } from '../../interfaces/stock-movement.interface';

/** A variant as the adjustment picks it. */
export interface AdjustableVariant {
  id: string;
  label: string;
  stockQuantity: number;
}

interface StockAdjustmentFormControls {
  variantId: FormControl<string | null>;
  countedQuantity: FormControl<number | null>;
  reason: FormControl<string | null>;
}

/**
 * Sets a variant to the quantity counted on the shelf, with the reason (074 US4). Presentational: the parent
 * sends it; `resetKey` changes once the API accepted it, which empties the form for the next count.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-stock-adjustment-form',
  imports: [DecimalPipe, ReactiveFormsModule, TranslatePipe, ButtonModule, InputNumberModule, InputTextModule, SelectModule],
  templateUrl: './stock-adjustment-form.component.html',
  styleUrl: './stock-adjustment-form.component.scss',
})
export class StockAdjustmentFormComponent {
  readonly variants = input.required<AdjustableVariant[]>();
  readonly loading = input(false);
  readonly resetKey = input(0);

  readonly adjust = output<StockAdjustment>();

  protected readonly reasonMaxLength = STOCK_REASON_MAX_LENGTH;

  protected readonly form = new FormGroup<StockAdjustmentFormControls>({
    variantId: new FormControl<string | null>(null, [Validators.required]),
    countedQuantity: new FormControl<number | null>(null, [Validators.required, Validators.min(0)]),
    reason: new FormControl<string | null>(null, [
      Validators.required,
      Validators.maxLength(STOCK_REASON_MAX_LENGTH),
    ]),
  });

  private readonly value = toSignal(this.form.valueChanges.pipe(startWith(this.form.value)), {
    initialValue: this.form.value,
  });

  /** Counted minus current: what the movement will record. Null until both are known. */
  protected readonly difference = computed<number | null>(() => {
    const { variantId, countedQuantity } = this.value();
    const variant = this.variants().find(v => v.id === variantId);
    return variant && countedQuantity != null ? countedQuantity - variant.stockQuantity : null;
  });

  constructor() {
    // A single variant is picked for the user.
    effect(() => {
      const variants = this.variants();
      if (variants.length === 1 && !this.form.controls.variantId.value) {
        this.form.controls.variantId.setValue(variants[0].id);
      }
    });

    effect(() => {
      if (this.resetKey() > 0) {
        // Only a new key resets: the variants change right after (the product reloads) and must not.
        const variants = untracked(() => this.variants());
        const single = variants.length === 1 ? variants[0].id : null;
        this.form.reset({ variantId: single, countedQuantity: null, reason: null });
      }
    });
  }

  protected onSubmit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const { variantId, countedQuantity, reason } = this.form.getRawValue();
    const trimmed = reason?.trim() ?? '';
    if (!trimmed) {
      this.form.controls.reason.setErrors({ required: true });
      this.form.controls.reason.markAsTouched();
      return;
    }
    this.adjust.emit({ variantId: variantId!, countedQuantity: countedQuantity!, reason: trimmed });
  }
}
