import { ChangeDetectionStrategy, Component, Input, output } from '@angular/core';
import { ReactiveFormsModule, UntypedFormGroup, Validators } from '@angular/forms';
import { Options } from '@app/shared/interceptors/options.interface';
import { TranslatePipe } from '@ngx-translate/core';
import { FloatLabelModule } from 'primeng/floatlabel';
import { SelectChangeEvent, SelectModule } from 'primeng/select';
import { FormErrorComponent } from '../form-error/form-error.component';
import { ControlViewSyncDirective } from '@app/shared/directives/control-view-sync.directive';
import { uniqueId } from '@app/shared/utils/unique-id.util';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-select-field',
  imports: [ReactiveFormsModule, ControlViewSyncDirective, SelectModule, FloatLabelModule, TranslatePipe, FormErrorComponent],
  templateUrl: './select-field.component.html',
  styleUrl: './select-field.component.scss',
})
export class SelectFieldComponent {
  @Input({ required: true }) parentForm!: UntypedFormGroup;
  @Input({ required: true }) controlName!: string;
  @Input() label?: string;
  @Input() placeholder?: string;
  @Input() id?: string;
  @Input() options?: Options[] = [];
  @Input() loading: boolean = false;
  @Input() disabled: boolean = false;
  @Input() showClear: boolean = false;
  @Input() filter: boolean = false;

  onSelect = output<SelectChangeEvent>();

  objectKeys = Object.keys;
  Validators = Validators;

  private readonly uid = uniqueId('field');

  /** `id` when given, otherwise unique per instance (see uniqueId). */
  protected get inputId(): string {
    return this.id ?? `${this.controlName}-${this.uid}`;
  }

  protected get required(): boolean {
    return this.parentForm.controls[this.controlName].hasValidator(Validators.required);
  }
}
