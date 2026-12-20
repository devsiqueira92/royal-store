import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { CurrencyPipe } from '@angular/common';
import { FormArray, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { InputNumberModule } from 'primeng/inputnumber';
import { TableModule } from 'primeng/table';
import { distinctUntilChanged, map, startWith, switchMap } from 'rxjs';
import { PURCHASE_LIMITS, PurchaseItemFormControls } from '../../interfaces/purchase.interface';
import { lineTotal } from '../../utils/purchase-totals.util';

/**
 * The draft's lines: quantity and unit cost are typed here, the line total follows. Presentational over the
 * page's form array: the page adds lines (from the search) and removes the one reported.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-purchase-items',
  imports: [CurrencyPipe, ReactiveFormsModule, TranslatePipe, ButtonModule, InputNumberModule, TableModule],
  templateUrl: './purchase-items.component.html',
  styleUrl: './purchase-items.component.scss',
})
export class PurchaseItemsComponent {
  readonly items = input.required<FormArray<FormGroup<PurchaseItemFormControls>>>();

  readonly remove = output<number>();

  /**
   * The lines as a new array whenever one is added or removed: `push`/`removeAt` change `controls` in
   * place, which the table (OnPush, zoneless) would never notice.
   */
  protected readonly rows = toSignal(
    toObservable(this.items).pipe(
      switchMap(items =>
        items.valueChanges.pipe(
          startWith(null),
          map(() => [...items.controls]),
        ),
      ),
      distinctUntilChanged((a, b) => a.length === b.length && a.every((group, i) => group === b[i])),
    ),
    { initialValue: [] as FormGroup<PurchaseItemFormControls>[] },
  );

  protected readonly quantityDecimals = PURCHASE_LIMITS.quantityDecimals;
  protected readonly costDecimals = PURCHASE_LIMITS.unitCostDecimals;

  protected lineTotal(group: FormGroup<PurchaseItemFormControls>): number {
    const { quantity, unitCost } = group.getRawValue();
    return lineTotal(quantity ?? 0, unitCost ?? 0);
  }
}
