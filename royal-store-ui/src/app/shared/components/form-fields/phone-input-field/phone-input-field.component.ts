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
import { phoneMask } from '@app/shared/utils/mask.util';

/**
 * Brazilian phone with DDD: "(11) 3456-7890" for a landline, "(11) 93456-7890"
 * for a mobile — the mask grows with the 11th digit. The control keeps the
 * digits only ("11934567890"). Pair it with `phoneValidator`.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-phone-input-field',
  imports: [
    ReactiveFormsModule,
    ControlViewSyncDirective,
    MaskDirective,
    InputTextModule,
    FloatLabelModule,
    TranslatePipe,
    FormErrorComponent,
  ],
  templateUrl: './phone-input-field.component.html',
  styleUrl: './phone-input-field.component.scss',
})
export class PhoneInputFieldComponent {
  parentForm = input.required<UntypedFormGroup>();
  controlName = input.required<string>();
  label = input<string>();
  placeholder = input<string>();
  id = input<string>();
  /** Defaults to `off`, like the other internal form fields; pass `tel` for the user's own number. */
  autocomplete = input<string>('off');

  blurred = output<void>();

  protected readonly mask = phoneMask;

  protected readonly control = computed<AbstractControl<string | null>>(
    () => this.parentForm().controls[this.controlName()],
  );

  protected readonly Validators = Validators;
}
