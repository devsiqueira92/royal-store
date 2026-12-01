import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { map, race, take } from 'rxjs';
import { InputFieldComponent } from '@app/shared/components/form-fields/input-field/input-field.component';
import { DocumentInputFieldComponent } from '@app/shared/components/form-fields/document-input-field/document-input-field.component';
import { PhoneInputFieldComponent } from '@app/shared/components/form-fields/phone-input-field/phone-input-field.component';
import { DatepickerFieldComponent } from '@app/shared/components/form-fields/datepicker-field/datepicker-field.component';
import { documentValidator } from '@app/shared/validators/document.validator';
import { phoneValidator } from '@app/shared/validators/phone.validator';
import { formatDateOnly, parseDateOnly } from '@app/shared/utils/date-only.util';
import { AccountFacade } from '@app/features/profile/facade/account.facade';
import { UserProfile } from '@app/features/profile/interfaces/user-account.interface';
import { focusFirstInvalid } from '@app/features/profile/utils/account-validators';
import { OnboardingStepActionsComponent } from '../../components/onboarding-step-actions/onboarding-step-actions.component';
import { OnboardingStepPageComponent } from '../../components/onboarding-step-page/onboarding-step-page.component';
import { OnboardingFlowService } from '../../services/onboarding-flow.service';

interface OnboardingProfileFormControls {
  fullName: FormControl<string | null>;
  document: FormControl<string | null>;
  phone: FormControl<string | null>;
  birthDate: FormControl<Date | null>;
}

/**
 * Optional step — name, CPF or CNPJ, phone and birth date, saved to the user's "Dados cadastrais"
 * (`PUT api/account/profile`). Untouched data moves on without a request; "Pular" never saves.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-onboarding-profile',
  imports: [
    ReactiveFormsModule,
    TranslatePipe,
    InputFieldComponent,
    DocumentInputFieldComponent,
    PhoneInputFieldComponent,
    DatepickerFieldComponent,
    OnboardingStepActionsComponent,
    OnboardingStepPageComponent,
  ],
  templateUrl: './onboarding-profile.component.html',
  styleUrl: './onboarding-profile.component.scss',
})
export class OnboardingProfileComponent {
  private readonly flow = inject(OnboardingFlowService);
  private readonly accountFacade = inject(AccountFacade);
  private readonly destroyRef = inject(DestroyRef);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  private readonly profile = this.accountFacade.profile;
  protected readonly saving = this.accountFacade.pending('saveProfile');
  protected readonly isLast = computed(() => this.flow.isLast('profile'));
  protected readonly finishing = this.flow.finishing;
  protected readonly today = new Date();

  protected readonly form = new FormGroup<OnboardingProfileFormControls>({
    fullName: new FormControl(null, [Validators.required, Validators.maxLength(150)]),
    document: new FormControl(null, [documentValidator]),
    phone: new FormControl(null, [phoneValidator]),
    birthDate: new FormControl<Date | null>(null),
  });

  constructor() {
    // Prefilled with what the account already holds (the name given at sign-up, at least).
    effect(() => {
      const profile = this.profile();
      if (profile) {
        untracked(() => this.populate(profile));
      }
    });
  }

  protected onBack(): void {
    this.flow.back('profile');
  }

  protected onSkip(): void {
    this.flow.next('profile');
  }

  protected onNext(): void {
    if (this.form.pristine) {
      this.flow.next('profile');
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      focusFirstInvalid(this.host.nativeElement);
      return;
    }

    const { fullName, document, phone, birthDate } = this.form.getRawValue();
    // One answer per attempt: a failure (toast shown globally) leaves the user here to fix it.
    race(
      this.accountFacade.profileSaved$.pipe(map(() => true)),
      this.accountFacade.profileSaveFailed$.pipe(map(() => false)),
    )
      .pipe(take(1), takeUntilDestroyed(this.destroyRef))
      .subscribe(saved => {
        if (saved) {
          this.flow.next('profile');
        }
      });

    this.accountFacade.updateProfile({
      fullName: (fullName ?? '').trim(),
      // Not asked here: keep the one on file instead of clearing it.
      displayName: this.profile()?.displayName ?? null,
      document: document || null,
      phone: phone || null,
      birthDate: formatDateOnly(birthDate),
    });
  }

  private populate(profile: UserProfile): void {
    if (this.form.dirty) {
      return;
    }
    this.form.reset({
      fullName: profile.fullName || null,
      document: profile.document,
      phone: profile.phone,
      birthDate: parseDateOnly(profile.birthDate),
    });
  }
}
