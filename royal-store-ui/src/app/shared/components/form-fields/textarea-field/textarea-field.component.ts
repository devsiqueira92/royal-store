import { ChangeDetectionStrategy, Component, Input } from '@angular/core';
import { ReactiveFormsModule, UntypedFormGroup, Validators } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { FloatLabelModule } from 'primeng/floatlabel';
import { TextareaModule } from 'primeng/textarea';
import { FormErrorComponent } from '../form-error/form-error.component';
import { ControlViewSyncDirective } from '@app/shared/directives/control-view-sync.directive';
import { uniqueId } from '@app/shared/utils/unique-id.util';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-textarea-field',
  imports: [
    ReactiveFormsModule,
    ControlViewSyncDirective,
    TextareaModule,
    FloatLabelModule,
    TranslatePipe,
    FormErrorComponent,
  ],
  templateUrl: './textarea-field.component.html',
  styleUrl: './textarea-field.component.scss',
})
export class TextareaFieldComponent {
  @Input({ required: true }) parentForm!: UntypedFormGroup;
  @Input({ required: true }) controlName!: string;
  @Input() label?: string;
  @Input() placeholder?: string;
  @Input() id?: string;
  @Input() rows: number = 3;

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
