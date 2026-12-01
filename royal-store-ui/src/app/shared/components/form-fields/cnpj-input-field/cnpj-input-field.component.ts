import {
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
  output,
} from '@angular/core';
import {
  AbstractControl,
  ReactiveFormsModule,
  UntypedFormGroup,
  Validators,
} from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { FloatLabelModule } from 'primeng/floatlabel';
import { InputTextModule } from 'primeng/inputtext';
import { FormErrorComponent } from '../form-error/form-error.component';
import { ControlViewSyncDirective } from '@app/shared/directives/control-view-sync.directive';
import { MaskDirective } from '@app/shared/directives/mask.directive';
import { CNPJ_MASK } from '@app/shared/utils/mask.util';

/**
 * CNPJ field, alphanumeric format included (IN RFB 2.229/2024): shows
 * "12.ABC.345/01DE-35" while the control keeps the 14 characters only
 * ("12ABC34501DE35"), upper-cased. Pair the control with `cnpjValidator`.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-cnpj-input-field',
  imports: [
    ReactiveFormsModule,
    ControlViewSyncDirective,
    MaskDirective,
    InputTextModule,
    FloatLabelModule,
    TranslatePipe,
    FormErrorComponent,
  ],
  templateUrl: './cnpj-input-field.component.html',
  styleUrl: './cnpj-input-field.component.scss',
})
export class CnpjInputFieldComponent {
  parentForm = input.required<UntypedFormGroup>();
  controlName = input.required<string>();
  label = input<string>();
  placeholder = input<string>();
  id = input<string>();
  /** Defaults to `off`, like the other internal form fields. */
  autocomplete = input<string>('off');

  blurred = output<void>();

  protected readonly mask = CNPJ_MASK;

  protected readonly control = computed<AbstractControl<string | null>>(
    () => this.parentForm().controls[this.controlName()],
  );

  protected readonly Validators = Validators;
}
