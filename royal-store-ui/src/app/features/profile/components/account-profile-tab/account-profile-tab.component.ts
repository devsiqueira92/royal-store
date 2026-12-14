import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { FEATURE_FLAGS } from '@app/core/feature-flags/feature-flags';
import { AvatarModule } from 'primeng/avatar';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { SkeletonModule } from 'primeng/skeleton';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { InputFieldComponent } from '@app/shared/components/form-fields/input-field/input-field.component';
import { PhoneInputFieldComponent } from '@app/shared/components/form-fields/phone-input-field/phone-input-field.component';
import { DocumentInputFieldComponent } from '@app/shared/components/form-fields/document-input-field/document-input-field.component';
import { documentValidator } from '@app/shared/validators/document.validator';
import { phoneValidator } from '@app/shared/validators/phone.validator';
import { DatepickerFieldComponent } from '@app/shared/components/form-fields/datepicker-field/datepicker-field.component';
import { PlainDatePipe } from '@app/shared/pipes/plain-date.pipe';
import { formatDateOnly, parseDateOnly } from '@app/shared/utils/date-only.util';
import {
  AccountProfileFormControls,
  UpdateProfileRequest,
  UserProfile,
} from '../../interfaces/user-account.interface';
import { AccountFacade } from '../../facade/account.facade';
import { AccountActionService } from '../../services/account-action.service';
import { UserAccountMockService } from '../../services/user-account-mock.service';
import { formatDocument, initialsOf, maskDocument } from '../../utils/account-format.util';
import { focusFirstInvalid } from '../../utils/account-validators';

type DocumentMode = 'masked' | 'visible' | 'editing';

const MAX_AVATAR_BYTES = 2 * 1024 * 1024;
const AVATAR_TYPES = ['image/png', 'image/jpeg', 'image/webp'];

/**
 * Tab `profile` — identity + personal data from `api/account/profile` (NgRx). The avatar has no
 * endpoint yet (no blob storage), so upload/removal stay on the mock service.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-account-profile-tab',
  imports: [
    ReactiveFormsModule,
    TranslatePipe,
    AvatarModule,
    ButtonModule,
    DialogModule,
    SkeletonModule,
    TagModule,
    TooltipModule,
    InputFieldComponent,
    PhoneInputFieldComponent,
    DocumentInputFieldComponent,
    DatepickerFieldComponent,
    PlainDatePipe,
  ],
  providers: [AccountActionService],
  templateUrl: './account-profile-tab.component.html',
  styleUrl: './account-profile-tab.component.scss',
})
export class AccountProfileTabComponent implements OnInit {
  private readonly accountService = inject(UserAccountMockService);
  private readonly facade = inject(AccountFacade);
  private readonly actions = inject(AccountActionService);
  protected readonly fileUploadsEnabled = inject(FEATURE_FLAGS).fileUploads;
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  /** Mock-only until avatar storage exists; undefined = nothing loaded from the mock yet. */
  private readonly avatarUrl = signal<string | null | undefined>(undefined);

  protected readonly profile = computed<UserProfile | null>(() => {
    const profile = this.facade.profile();
    const avatarUrl = this.avatarUrl();
    return profile ? { ...profile, avatarUrl: avatarUrl === undefined ? profile.avatarUrl : avatarUrl } : null;
  });
  protected readonly saving = this.facade.pending('saveProfile');
  protected readonly uploadingAvatar = computed(() => this.actions.isPending('uploadAvatar'));
  protected readonly removingAvatar = computed(() => this.actions.isPending('removeAvatar'));

  protected readonly today = new Date();
  protected readonly formGroup = new FormGroup<AccountProfileFormControls>({
    fullName: new FormControl(null, [Validators.required, Validators.maxLength(150)]),
    displayName: new FormControl(null, [Validators.maxLength(60)]),
    document: new FormControl(
      { value: null, disabled: true },
      [Validators.required, documentValidator],
    ),
    phone: new FormControl(null, [phoneValidator]),
    birthDate: new FormControl<Date | null>(null),
  });

  protected readonly documentMode = signal<DocumentMode>('masked');
  protected readonly initials = computed(() => initialsOf(this.profile()?.fullName ?? ''));
  protected readonly documentDisplay = computed(() => {
    const document = this.profile()?.document ?? '';
    return this.documentMode() === 'visible' ? formatDocument(document) : maskDocument(document);
  });

  protected readonly avatarDialogOpen = signal(false);
  protected readonly avatarPreview = signal<string | null>(null);
  protected readonly avatarError = signal<string | null>(null);

  constructor() {
    effect(() => {
      const profile = this.profile();
      if (profile) {
        this.populate(profile);
      }
    });
  }

  ngOnInit(): void {
    this.facade.loadProfile();
    this.actions.load(this.accountService.getProfile(), mock => this.avatarUrl.set(mock.avatarUrl));
  }

  protected toggleDocumentVisibility(): void {
    this.documentMode.update(mode => (mode === 'visible' ? 'masked' : 'visible'));
  }

  protected editDocument(): void {
    this.documentMode.set('editing');
    this.formGroup.controls.document.enable();
  }

  protected onReset(): void {
    const profile = this.profile();
    if (profile) {
      this.populate(profile);
    }
  }

  protected onSubmit(): void {
    if (this.formGroup.invalid) {
      this.formGroup.markAllAsTouched();
      focusFirstInvalid(this.host.nativeElement);
      return;
    }

    const { fullName, displayName, document, phone, birthDate } = this.formGroup.getRawValue();
    const request: UpdateProfileRequest = {
      fullName: (fullName ?? '').trim(),
      displayName: displayName?.trim() || null,
      // Blank keeps the document on file (the API never clears it).
      document: document || null,
      phone: phone || null,
      birthDate: formatDateOnly(birthDate),
    };

    this.facade.updateProfile(request);
  }

  protected onRemoveAvatar(): void {
    this.actions.run('removeAvatar', this.accountService.removeAvatar(), mock => {
      this.avatarUrl.set(mock.avatarUrl);
      this.actions.toast('avatarRemoved');
    });
  }

  protected openAvatarDialog(): void {
    this.avatarPreview.set(null);
    this.avatarError.set(null);
    this.avatarDialogOpen.set(true);
  }

  protected closeAvatarDialog(): void {
    this.avatarDialogOpen.set(false);
  }

  protected onAvatarSelected(event: Event): void {
    const file = (event.target as HTMLInputElement).files?.[0];
    (event.target as HTMLInputElement).value = '';
    if (!file) {
      return;
    }

    if (!AVATAR_TYPES.includes(file.type)) {
      this.avatarError.set('account.profile.avatar.invalidType');
      return;
    }
    if (file.size > MAX_AVATAR_BYTES) {
      this.avatarError.set('account.profile.avatar.tooLarge');
      return;
    }

    const reader = new FileReader();
    reader.onload = () => {
      this.avatarError.set(null);
      this.avatarPreview.set(reader.result as string);
    };
    reader.readAsDataURL(file);
  }

  protected confirmAvatar(): void {
    const preview = this.avatarPreview();
    if (!preview) {
      return;
    }

    this.actions.run('uploadAvatar', this.accountService.uploadAvatar(preview), mock => {
      this.avatarUrl.set(mock.avatarUrl);
      this.closeAvatarDialog();
      this.actions.toast('avatarUploaded');
    });
  }

  private populate(profile: UserProfile): void {
    this.documentMode.set('masked');
    this.formGroup.controls.document.disable();
    this.formGroup.reset({
      fullName: profile.fullName,
      displayName: profile.displayName,
      document: profile.document,
      phone: profile.phone,
      birthDate: parseDateOnly(profile.birthDate),
    });
  }
}
