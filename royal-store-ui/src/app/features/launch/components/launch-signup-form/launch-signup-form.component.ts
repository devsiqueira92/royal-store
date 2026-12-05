import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  inject,
  input,
  output,
} from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { CheckboxModule } from 'primeng/checkbox';
import { ButtonComponent } from '@app/shared/components/button/button.component';
import { InputFieldComponent } from '@app/shared/components/form-fields/input-field/input-field.component';
import { PhoneInputFieldComponent } from '@app/shared/components/form-fields/phone-input-field/phone-input-field.component';
import { LaunchSignupError, LaunchSignupForm, LaunchTerms } from '../../interfaces/launch.interface';

/** Fields, consent and messages of the sign-up. The page owns the form, so what was typed survives a move between the
 * side panel and the dialog. */
@Component({
  selector: 'app-launch-signup-form',
  imports: [
    ReactiveFormsModule,
    TranslatePipe,
    CheckboxModule,
    ButtonComponent,
    InputFieldComponent,
    PhoneInputFieldComponent,
  ],
  templateUrl: './launch-signup-form.component.html',
  styleUrl: './launch-signup-form.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LaunchSignupFormComponent {
  readonly form = input.required<LaunchSignupForm>();
  /** Null until it arrives. There is nothing to accept without it. */
  readonly terms = input.required<LaunchTerms | null>();
  readonly termsFailed = input(false);
  readonly sending = input(false);
  readonly error = input<LaunchSignupError | null>(null);

  readonly submitted = output<void>();
  readonly retryTerms = output<void>();
  readonly privacyOpened = output<void>();

  constructor() {
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    afterNextRender(() => host.querySelector('input')?.focus({ preventScroll: true }));
  }

  protected submit(): void {
    if (this.form().invalid) {
      this.form().markAllAsTouched();
      return;
    }
    this.submitted.emit();
  }
}
