import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslatePipe } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { DialogModule } from 'primeng/dialog';
import { FloatLabelModule } from 'primeng/floatlabel';
import { PasswordModule } from 'primeng/password';
import { FormErrorComponent } from '@app/shared/components/form-fields/form-error/form-error.component';
import { AccountFacade } from '../../facade/account.facade';
import { AccountActionService } from '../../services/account-action.service';
import { UserAccountMockService } from '../../services/user-account-mock.service';

interface DeleteAccountFormControls {
  password: FormControl<string | null>;
  acknowledged: FormControl<boolean>;
}

/**
 * Tab `privacy` — account deletion goes to `api/account/deletion` (NgRx): it is scheduled for
 * 30 days later and signs the user out. The LGPD export has no endpoint yet (mock).
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'app-account-privacy-tab',
  imports: [
    ReactiveFormsModule,
    TranslatePipe,
    ButtonModule,
    CheckboxModule,
    DialogModule,
    FloatLabelModule,
    PasswordModule,
    FormErrorComponent,
  ],
  providers: [AccountActionService],
  templateUrl: './account-privacy-tab.component.html',
  styleUrl: './account-privacy-tab.component.scss',
})
export class AccountPrivacyTabComponent {
  private readonly accountService = inject(UserAccountMockService);
  private readonly facade = inject(AccountFacade);
  private readonly actions = inject(AccountActionService);

  protected readonly exporting = computed(() => this.actions.isPending('exportData'));
  protected readonly deleting = this.facade.pending('deleteAccount');

  protected readonly deleteDialogOpen = signal(false);
  protected readonly deleteForm = new FormGroup<DeleteAccountFormControls>({
    password: new FormControl(null, [Validators.required]),
    acknowledged: new FormControl(false, { nonNullable: true, validators: [Validators.requiredTrue] }),
  });

  protected readonly consequences = ['data', 'sales', 'subscription', 'team'];

  protected onExportData(): void {
    this.actions.run('exportData', this.accountService.requestDataExport(), () =>
      this.actions.toast('exportRequested'),
    );
  }

  protected openDeleteDialog(): void {
    this.deleteForm.reset({ password: null, acknowledged: false });
    this.deleteDialogOpen.set(true);
  }

  protected closeDeleteDialog(): void {
    if (!this.deleting()) {
      this.deleteDialogOpen.set(false);
    }
  }

  protected onConfirmDelete(): void {
    if (this.deleteForm.invalid) {
      this.deleteForm.markAllAsTouched();
      return;
    }

    // Success signs the user out (store effect), which leaves this page; a failure keeps the
    // dialog open so the password can be retyped.
    this.facade.requestDeletion(this.deleteForm.controls.password.value!);
  }
}
