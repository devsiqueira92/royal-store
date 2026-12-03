import {
  ChangeDetectionStrategy,
  computed,
  Component,
  input,
  output,
} from '@angular/core';
import {
  ReactiveFormsModule,
  UntypedFormGroup,
  Validators,
} from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { FloatLabelModule } from 'primeng/floatlabel';
import { MessageModule } from 'primeng/message';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputGroupModule } from 'primeng/inputgroup';
import { InputGroupAddonModule } from 'primeng/inputgroupaddon';
import { InputTextModule } from 'primeng/inputtext';
import { FormErrorComponent } from '../form-error/form-error.component';
import { NumberInputDirective } from '@app/shared/directives/number-input.directive';
import { NumberInputFormat } from '@app/shared/utils/number-input.util';
import { ControlViewSyncDirective } from '@app/shared/directives/control-view-sync.directive';
import { uniqueId } from '@app/shared/utils/unique-id.util';

@Component({
  // changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-input-number-field',
  imports: [
    ReactiveFormsModule,
    ControlViewSyncDirective,
    NumberInputDirective,
    MessageModule,
    FloatLabelModule,
    TranslatePipe,
    InputNumberModule,
    InputGroupModule,
    InputGroupAddonModule,
    InputTextModule,
    FormErrorComponent,
  ],
  templateUrl: './input-number-field.component.html',
  styleUrl: './input-number-field.component.scss',
})
export class InputNumberFieldComponent {
  parentForm = input.required<UntypedFormGroup>();
  controlName = input.required<string>();
  label = input<string>();
  id = input<string>();
  /** An emptied `currency` is 0; an emptied `percent` or `decimal` is null. */
  mode = input<'currency' | 'percent' | 'decimal'>('currency');
  /**
   * Digits after the point. They fill from the right, without typing a separator: 3, 1, 5 → 3.15.
   * Null types freely instead, for forms that react to every key.
   */
  decimals = input<number | null>(2);
  min = input<number>();
  step = input<number>();
  prefix = input<string>('R$');
  suffix = input<string>('');
  /** Accessible name when the field has no visible label (e.g. a price-table cell). */
  ariaLabel = input<string>();

  blurred = output<void>();

  objectKeys = Object.keys;
  Validators = Validators;

  private readonly uid = uniqueId('field');
  /** The label's `for` used to point at `id()`, which the input never had. */
  protected readonly inputId = computed(
    () => this.id() ?? `${this.controlName()}-${this.uid}`,
  );

  /** Percentages and measures take a minus unless `min` rules it out. */
  protected readonly format = computed<NumberInputFormat>(() => {
    const isCurrency = this.mode() === 'currency';
    return {
      decimals: this.decimals(),
      allowNegative: !isCurrency && (this.min() ?? -1) < 0,
      emptyIsZero: isCurrency,
    };
  });

  /** Phones' number pads have no minus key. */
  protected readonly inputMode = computed(() => {
    const { allowNegative, decimals } = this.format();
    return allowNegative ? 'text' : decimals === null ? 'decimal' : 'numeric';
  });
}
