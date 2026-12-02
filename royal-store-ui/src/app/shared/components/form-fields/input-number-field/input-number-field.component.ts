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
import { ControlViewSyncDirective } from '@app/shared/directives/control-view-sync.directive';
import { uniqueId } from '@app/shared/utils/unique-id.util';

@Component({
  // changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-input-number-field',
  imports: [
    ReactiveFormsModule,
    ControlViewSyncDirective,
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
  /** `decimal`: free fractional number (e.g. mm), parsed like `percent`. */
  mode = input<'currency' | 'percent' | 'decimal'>('currency');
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
  protected readonly inputId = computed(() => this.id() ?? `${this.controlName()}-${this.uid}`);

  formatCurrency(event: Event): void {
    const inputElement = event.target as HTMLInputElement;
    if (!inputElement) return;

    if (this.mode() !== 'currency') {
      const value = parseFloat(inputElement.value.replace(',', '.'));
      this.parentForm().controls[this.controlName()].setValue(
        Number.isNaN(value) ? null : value,
        {
          emitModelToViewChange: false,
        },
      );
      return;
    }

    const numericString = inputElement.value.replace(/\D/g, '');
    const cents = parseInt(numericString || '0', 10);
    const floatValue = cents / 100;
    this.parentForm().controls[this.controlName()].setValue(floatValue, {
      emitModelToViewChange: false,
    });
    inputElement.value = floatValue.toFixed(2);
  }
}
