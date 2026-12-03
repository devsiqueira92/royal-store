import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, OnInit, output } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { SkeletonModule } from 'primeng/skeleton';
import { PriceList } from '@app/features/price-list/interfaces/price-list.interface';
import { InputNumberFieldComponent } from '@app/shared/components/form-fields/input-number-field/input-number-field.component';
import { SignedPercentPipe } from '@app/shared/pipes/signed-percent.pipe';
import { PricingInput } from '../../interfaces/pricing.interface';
import { pricesByList } from '../../utils/list-prices.util';

/**
 * Confirms a product's new price: starts at the suggestion, can be rounded, and shows what each price list
 * will charge before anything is saved. Presentational: the page saves.
 */
@Component({
  selector: 'app-pricing-apply',
  imports: [
    CurrencyPipe,
    DecimalPipe,
    TranslatePipe,
    ButtonModule,
    SkeletonModule,
    InputNumberFieldComponent,
    SignedPercentPipe,
  ],
  templateUrl: './pricing-apply.component.html',
  styleUrl: './pricing-apply.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PricingApplyComponent implements OnInit {
  readonly suggestedPrice = input.required<number>();
  readonly currentPrice = input<number | null>(null);
  readonly pricingInput = input.required<PricingInput>();
  readonly priceLists = input.required<readonly PriceList[]>();
  readonly listsLoading = input(false);
  readonly isContribution = input(false);
  readonly saving = input(false);

  readonly applied = output<number>();
  readonly cancelled = output<void>();

  protected readonly form = new FormGroup({
    price: new FormControl<number | null>(null, [Validators.required, Validators.min(0.01)]),
  });
  private readonly price = toSignal(this.form.controls.price.valueChanges, { initialValue: null });

  protected readonly prices = computed(() =>
    pricesByList(this.price() ?? 0, this.priceLists(), this.pricingInput()),
  );

  ngOnInit(): void {
    this.form.controls.price.setValue(this.suggestedPrice());
  }

  protected submit(): void {
    const { price } = this.form.getRawValue();
    if (this.form.invalid || price === null) {
      this.form.markAllAsTouched();
      return;
    }
    if (!this.saving() && !this.listsLoading()) {
      this.applied.emit(price);
    }
  }
}
