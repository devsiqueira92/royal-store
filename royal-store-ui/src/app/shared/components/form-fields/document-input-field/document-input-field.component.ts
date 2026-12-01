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
import { documentMask } from '@app/shared/utils/mask.util';

/**
 * CPF or CNPJ in one field: the mask follows what is typed ("123.456.789-09"
 * up to 11 digits; "12.ABC.345/01DE-35" from the 12th character or the first
 * letter — alphanumeric CNPJ, IN RFB 2.229/2024). The control keeps the
 * characters only, upper-cased. Pair it with `documentValidator`.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-document-input-field',
  imports: [
    ReactiveFormsModule,
    ControlViewSyncDirective,
    MaskDirective,
    InputTextModule,
    FloatLabelModule,
    TranslatePipe,
    FormErrorComponent,
  ],
  templateUrl: './document-input-field.component.html',
  styleUrl: './document-input-field.component.scss',
})
export class DocumentInputFieldComponent {
  parentForm = input.required<UntypedFormGroup>();
  controlName = input.required<string>();
  label = input<string>();
  placeholder = input<string>();
  id = input<string>();
  /** Defaults to `off`, like the other internal form fields. */
  autocomplete = input<string>('off');

  blurred = output<void>();

  protected readonly mask = documentMask;

  protected readonly control = computed<AbstractControl<string | null>>(
    () => this.parentForm().controls[this.controlName()],
  );

  protected readonly Validators = Validators;
}
